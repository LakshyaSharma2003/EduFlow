using StudentService.Clients;
using StudentService.DTOs;
using StudentService.Models;
using StudentService.Repositories.Interfaces;
using StudentService.Services.Interfaces;

namespace StudentService.Services.Implementations
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly IEnrollmentRepository _enrollRepo;
        private readonly IStudentRepository _studentRepo;
        private readonly ICourseClient _courseClient;
        private readonly ILogger<EnrollmentService> _logger;

        public EnrollmentService(
            IEnrollmentRepository enrollRepo,
            IStudentRepository studentRepo,
            ICourseClient courseClient,
            ILogger<EnrollmentService> logger)
        {
            _enrollRepo = enrollRepo;
            _studentRepo = studentRepo;
            _courseClient = courseClient;
            _logger = logger;
        }

        // ── Read operations ──────────────────────────────────────

        public async Task<IEnumerable<EnrollmentDTO>> GetAllEnrollmentsAsync()
        {
            var enrollments = await _enrollRepo.GetAllAsync();
            return enrollments.Select(MapToDto);
        }

        public async Task<EnrollmentDTO?> GetEnrollmentByIdAsync(int enrollID)
        {
            var enrollment = await _enrollRepo.GetByIdAsync(enrollID);
            return enrollment == null ? null : MapToDto(enrollment);
        }

        public async Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByStudentAsync(int studentID)
        {
            var enrollments = await _enrollRepo.GetByStudentIdAsync(studentID);
            return enrollments.Select(MapToDto);
        }

        public async Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByCourseAsync(int courseID)
        {
            var enrollments = await _enrollRepo.GetByCourseIdAsync(courseID);
            return enrollments.Select(MapToDto);
        }

        public async Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsBySemesterAsync(string semester)
        {
            var enrollments = await _enrollRepo.GetBySemesterAsync(semester);
            return enrollments.Select(MapToDto);
        }

        public async Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByStudentAndSemesterAsync(
            int studentID, string semester)
        {
            var enrollments = await _enrollRepo.GetByStudentAndSemesterAsync(studentID, semester);
            return enrollments.Select(MapToDto);
        }

        // ── Write operations ─────────────────────────────────────

        public async Task<(bool Success, string Message, EnrollmentDTO? Data)> EnrollStudentAsync(
            CreateEnrollmentDTO dto)
        {
            // 1. Validate student exists and is Active.
            var student = await _studentRepo.GetByIdAsync(dto.StudentID);
            if (student == null)
                return (false, $"StudentID {dto.StudentID} not found.", null);

            if (student.Status != "Active")
                return (false,
                    $"Student '{student.Name}' is {student.Status} and cannot be enrolled.", null);

            // 2. Prevent duplicate enrollment for the same course in the same semester.
            if (await _enrollRepo.ExistsAsync(dto.StudentID, dto.CourseID, dto.Semester))
                return (false,
                    $"Student is already enrolled in CourseID {dto.CourseID} for {dto.Semester}.", null);

            // 3. Verify course exists and is Active via CourseCatalogService (M3).
            var courseExists = await _courseClient.CourseExistsAndActiveAsync(dto.CourseID);
            if (!courseExists)
                return (false, $"CourseID {dto.CourseID} does not exist or is not active.", null);

            // 4. Prerequisite check — enforce before writing the enrollment row.
            var prereqFailMessage = await CheckPrerequisitesAsync(dto.StudentID, dto.CourseID);
            if (prereqFailMessage != null)
                return (false, prereqFailMessage, null);

            var enrollment = new Enrollment
            {
                StudentID = dto.StudentID,
                CourseID = dto.CourseID,
                Semester = dto.Semester,
                Status = "Active",
                EnrolledAt = DateTime.UtcNow
            };

            var created = await _enrollRepo.CreateAsync(enrollment);

            // Reload with Student navigation property populated for the DTO.
            var withNav = await _enrollRepo.GetByIdAsync(created.EnrollID);

            _logger.LogInformation(
                "Enrollment created — EnrollID {EnrollID} StudentID {StudentID} CourseID {CourseID} Semester {Semester}",
                created.EnrollID, dto.StudentID, dto.CourseID, dto.Semester);

            return (true, "Student enrolled successfully.", MapToDto(withNav!));
        }

        public async Task<IEnumerable<BulkEnrollmentResultDTO>> BulkEnrollAsync(BulkEnrollmentDTO dto)
        {
            // Validate the target course once — avoids repeated remote calls for every student.
            var courseExists = await _courseClient.CourseExistsAndActiveAsync(dto.CourseID);
            if (!courseExists)
            {
                return dto.StudentIDs.Select(id => new BulkEnrollmentResultDTO
                {
                    StudentID = id,
                    Success = false,
                    Message = $"CourseID {dto.CourseID} does not exist or is not active."
                });
            }

            // Fetch prerequisite list once for the course — same list applies to every
            // student in this batch, so one HTTP call is sufficient.
            //
            // null means M3 was unreachable. We treat this as a hard-fail per student
            // (same policy as CourseExistsAndActiveAsync returning false) so that
            // a network hiccup cannot silently bypass prerequisite enforcement.
            var prereqIds = await _courseClient.GetPrerequisitesAsync(dto.CourseID);

            var results = new List<BulkEnrollmentResultDTO>();

            foreach (var studentID in dto.StudentIDs)
            {
                var student = await _studentRepo.GetByIdAsync(studentID);

                if (student == null)
                {
                    results.Add(new BulkEnrollmentResultDTO
                    {
                        StudentID = studentID,
                        Success = false,
                        Message = $"StudentID {studentID} not found."
                    });
                    continue;
                }

                if (student.Status != "Active")
                {
                    results.Add(new BulkEnrollmentResultDTO
                    {
                        StudentID = studentID,
                        Success = false,
                        Message = $"Student '{student.Name}' is {student.Status} and cannot be enrolled."
                    });
                    continue;
                }

                if (await _enrollRepo.ExistsAsync(studentID, dto.CourseID, dto.Semester))
                {
                    results.Add(new BulkEnrollmentResultDTO
                    {
                        StudentID = studentID,
                        Success = false,
                        Message = $"Already enrolled in CourseID {dto.CourseID} for {dto.Semester}."
                    });
                    continue;
                }

                // Prerequisite check — evaluate per student using the shared prereqIds list.
                if (prereqIds != null && prereqIds.Count > 0)
                {
                    var failMessage = await EvaluatePrerequisitesAsync(studentID, prereqIds);
                    if (failMessage != null)
                    {
                        results.Add(new BulkEnrollmentResultDTO
                        {
                            StudentID = studentID,
                            Success = false,
                            Message = failMessage
                        });
                        continue;
                    }
                }
                else if (prereqIds == null)
                {
                    // M3 was unreachable when we fetched prerequisites — block rather than
                    // silently skip the check.
                    results.Add(new BulkEnrollmentResultDTO
                    {
                        StudentID = studentID,
                        Success = false,
                        Message = $"Cannot verify prerequisites for CourseID {dto.CourseID}: " +
                                    "CourseCatalogService is unreachable. Try again later."
                    });
                    continue;
                }

                var enrollment = new Enrollment
                {
                    StudentID = studentID,
                    CourseID = dto.CourseID,
                    Semester = dto.Semester,
                    Status = "Active",
                    EnrolledAt = DateTime.UtcNow
                };

                var created = await _enrollRepo.CreateAsync(enrollment);

                _logger.LogInformation(
                    "Bulk enrollment — EnrollID {EnrollID} StudentID {StudentID} CourseID {CourseID}",
                    created.EnrollID, studentID, dto.CourseID);

                results.Add(new BulkEnrollmentResultDTO
                {
                    StudentID = studentID,
                    Success = true,
                    Message = "Enrolled successfully.",
                    EnrollID = created.EnrollID
                });
            }

            return results;
        }

        public async Task<(bool Success, string Message)> DropEnrollmentAsync(
            int enrollID, string? reason)
        {
            var enrollment = await _enrollRepo.GetByIdAsync(enrollID);
            if (enrollment == null) return (false, "Enrollment not found.");

            if (enrollment.Status == "Dropped")
                return (false, "Enrollment has already been dropped.");

            if (enrollment.Status == "Completed")
                return (false, "Cannot drop a completed enrollment.");

            enrollment.Status = "Dropped";
            await _enrollRepo.UpdateAsync(enrollment);

            _logger.LogInformation(
                "Enrollment {EnrollID} dropped. Reason: {Reason}",
                enrollID, reason ?? "not provided");

            return (true, "Enrollment dropped successfully.");
        }

        public async Task<(bool Success, string Message)> SetGradeIdAsync(int enrollID, int gradeID)
        {
            var enrollment = await _enrollRepo.GetByIdAsync(enrollID);
            if (enrollment == null) return (false, "Enrollment not found.");

            if (enrollment.Status == "Dropped")
                return (false, "Cannot assign a grade to a dropped enrollment.");

            enrollment.GradeID = gradeID;
            enrollment.Status = "Completed";
            await _enrollRepo.UpdateAsync(enrollment);

            _logger.LogInformation(
                "GradeID {GradeID} linked to EnrollID {EnrollID}", gradeID, enrollID);

            return (true, "Grade linked to enrollment successfully.");
        }

        // ── Prerequisite helpers ─────────────────────────────────

        /// <summary>
        /// Entry point for single-enrollment prerequisite check.
        /// Fetches the course's prerequisite list from M3, then evaluates
        /// it against the student's completed enrollments.
        ///
        /// Returns null if the student satisfies all prerequisites (enrollment
        /// is allowed). Returns a human-readable error message otherwise.
        /// </summary>
        private async Task<string?> CheckPrerequisitesAsync(int studentID, int courseID)
        {
            var prereqIds = await _courseClient.GetPrerequisitesAsync(courseID);

            // null = M3 unreachable → hard-fail to prevent silent bypass.
            if (prereqIds == null)
            {
                return $"Cannot verify prerequisites for CourseID {courseID}: " +
                       "CourseCatalogService is unreachable. Try again later.";
            }

            // Empty list = no prerequisites → allow immediately.
            if (prereqIds.Count == 0)
                return null;

            return await EvaluatePrerequisitesAsync(studentID, prereqIds);
        }

        /// <summary>
        /// Checks whether the student has Completed enrollments for every
        /// CourseID in <paramref name="prereqIds"/>.
        ///
        /// "Completed" is the only qualifying status — Active (in-progress)
        /// and Dropped enrollments do not satisfy a prerequisite.
        ///
        /// Returns null on success, or an error message listing the unmet
        /// prerequisite CourseIDs.
        /// </summary>
        private async Task<string?> EvaluatePrerequisitesAsync(int studentID, List<int> prereqIds)
        {
            // Fetch all enrollments for this student in one DB call, then
            // filter in memory. Avoids N separate queries for N prerequisites.
            var allEnrollments = await _enrollRepo.GetByStudentIdAsync(studentID);

            // Build the set of CourseIDs the student has successfully completed.
            var completedCourseIds = allEnrollments
                .Where(e => e.Status == "Completed")
                .Select(e => e.CourseID)
                .ToHashSet();

            var unmet = prereqIds
                .Where(prereqId => !completedCourseIds.Contains(prereqId))
                .ToList();

            if (unmet.Count == 0)
                return null;

            var ids = string.Join(", ", unmet);
            return unmet.Count == 1
                ? $"Prerequisite not met: CourseID {ids} must be completed before enrolling."
                : $"Prerequisites not met: CourseIDs {ids} must be completed before enrolling.";
        }

        // ── Private helpers ──────────────────────────────────────

        private static EnrollmentDTO MapToDto(Enrollment e) => new EnrollmentDTO
        {
            EnrollID = e.EnrollID,
            StudentID = e.StudentID,
            CourseID = e.CourseID,
            Semester = e.Semester,
            Status = e.Status,
            EnrolledAt = e.EnrolledAt,
            GradeID = e.GradeID,
            StudentName = e.Student?.Name,
            StudentRollNumber = e.Student?.RollNumber
        };
    }
}
