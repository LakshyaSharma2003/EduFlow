using AttendanceTracking.Clients;
using AttendanceTracking.DTOs;
using AttendanceTracking.Models;
using AttendanceTracking.Repositories.Interfaces;
using AttendanceTracking.Services.Interfaces;
using EduFlow.Shared.Contracts;
using EduFlow.Shared.Errors;

namespace AttendanceTracking.Services.Implementations
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _repository;
        private readonly StudentClient _studentClient;
        private readonly AcademicClient _academicClient;

        public AttendanceService(
            IAttendanceRepository repository,
            StudentClient studentClient,
            AcademicClient academicClient)
        {
            _repository = repository;
            _studentClient = studentClient;
            _academicClient = academicClient;
        }

        public async Task RecordAttendanceAsync(CreateAttendanceDto dto, int recordedBy)
        {
            // Validate StudentID exists in M2 StudentService.
            var studentExists = await _studentClient.StudentExistsAsync(dto.StudentID);
            if (!studentExists)
            {
                throw new NotFoundException(
                    "STUDENT_NOT_FOUND",
                    "Student",
                    dto.StudentID);
            }

            // Validate CourseID exists in M5 CourseCatalogService.
            var courseExists = await _academicClient.CourseExistsAsync(dto.CourseID);
            if (!courseExists)
            {
                throw new NotFoundException(
                    "COURSE_NOT_FOUND",
                    "Course",
                    dto.CourseID);
            }

            if (_repository.Exists(dto.StudentID, dto.CourseID, dto.Date))
            {
                throw new ConflictException(
                    "ATTENDANCE_ALREADY_RECORDED",
                    $"Attendance for student {dto.StudentID} on {dto.Date:yyyy-MM-dd} " +
                    $"for course {dto.CourseID} already exists.");
            }

            // Status validation — DTO's RegularExpression catches most cases; this is belt-and-braces.
            if (dto.Status != "Present" && dto.Status != "Absent" && dto.Status != "Excused")
            {
                throw new ValidationException(
                    "INVALID_ATTENDANCE_STATUS",
                    "Status must be one of: Present, Absent, Excused.");
            }

            var attendance = new Attendance
            {
                StudentID = dto.StudentID,
                CourseID = dto.CourseID,
                Date = dto.Date,
                Status = dto.Status,
                RecordedByFK = recordedBy,
                RecordedAt = DateTime.UtcNow
            };

            await _repository.AddAsync(attendance);
        }

        public async Task<BulkAttendanceResult> RecordBulkAttendanceAsync(
            List<CreateAttendanceDto> records, int recordedBy)
        {
            var result = new BulkAttendanceResult();

            if (records == null || records.Count == 0)
                return result;

            // Pre-validation: collect distinct StudentIDs and CourseIDs from
            // the batch and verify each one ONCE against M2/M5 (not per row).
            // This caps cross-service calls at O(distinct IDs) instead of
            // O(rows) — a 500-row CSV with 20 unique students hits M2 20 times,
            // not 500 times. See CONTRIBUTING.md §7 (Patterns & Idioms).
            var distinctStudentIds = records.Select(r => r.StudentID).Distinct().ToList();
            var distinctCourseIds = records.Select(r => r.CourseID).Distinct().ToList();

            var validStudents = new HashSet<int>();
            var validCourses = new HashSet<int>();

            foreach (var sid in distinctStudentIds)
            {
                bool exists;
                try
                {
                    exists = await _studentClient.StudentExistsAsync(sid);
                }
                catch (Exception)
                {
                    // Upstream unreachable — treat as "cannot verify" and mark
                    // the ID as invalid. Every row using it will fail clearly,
                    // rather than the whole batch dying.
                    exists = false;
                }

                if (exists) validStudents.Add(sid);
            }

            foreach (var cid in distinctCourseIds)
            {
                bool exists;
                try
                {
                    exists = await _academicClient.CourseExistsAsync(cid);
                }
                catch (Exception)
                {
                    exists = false;
                }

                if (exists) validCourses.Add(cid);
            }

            // Insertion pass. Order of checks per row:
            //   1. StudentID validated upstream?
            //   2. CourseID validated upstream?
            //   3. Status one of Present/Absent/Excused?
            //   4. Duplicate already in DB? (upsert if status differs, skip if identical)
            //   5. Insert.
            foreach (var dto in records)
            {
                if (!validStudents.Contains(dto.StudentID))
                {
                    result.Failures.Add(
                        $"StudentID {dto.StudentID}: student not found in M2 (or M2 unreachable).");
                    continue;
                }

                if (!validCourses.Contains(dto.CourseID))
                {
                    result.Failures.Add(
                        $"CourseID {dto.CourseID}: course not found in M5 (or M5 unreachable).");
                    continue;
                }

                if (dto.Status != "Present" && dto.Status != "Absent" && dto.Status != "Excused")
                {
                    result.Failures.Add(
                        $"StudentID {dto.StudentID} on {dto.Date:yyyy-MM-dd}: invalid status '{dto.Status}'.");
                    continue;
                }

                var existing = _repository.GetByStudentCourseDate(dto.StudentID, dto.CourseID, dto.Date);
                if (existing != null)
                {
                    // Upsert — same faculty re-submitting for the same date means they're
                    // correcting a mistake. Update the status in place.
                    if (existing.Status != dto.Status)
                    {
                        existing.Status = dto.Status;
                        existing.RecordedByFK = recordedBy;
                        existing.RecordedAt = DateTime.UtcNow;
                        await _repository.UpdateAsync(existing);
                        result.InsertedCount++;
                    }
                    else
                    {
                        result.SkippedCount++;
                    }
                    continue;
                }

                await _repository.AddAsync(new Attendance
                {
                    StudentID = dto.StudentID,
                    CourseID = dto.CourseID,
                    Date = dto.Date,
                    Status = dto.Status,
                    RecordedByFK = recordedBy,
                    RecordedAt = DateTime.UtcNow
                });
                result.InsertedCount++;
            }

            return result;
        }

        public IEnumerable<Attendance> GetByStudent(int studentId)
            => _repository.GetByStudentId(studentId);

        public IEnumerable<Attendance> GetByCourse(int courseId)
            => _repository.GetByCourseId(courseId);

        public IEnumerable<Attendance> GetByDateRange(DateTime from, DateTime to)
            => _repository.GetByDateRange(from, to);

        public bool IsBelowThreshold(int studentId, int courseId, double threshold)
            => GetAttendancePercentage(studentId, courseId) < threshold;

        public double GetAttendancePercentage(int studentId, int courseId)
            => _repository.CalculateAttendancePercentage(studentId, courseId);

        public IEnumerable<AttendanceSummaryDto> GetAttendanceSummary()
        {
            // Aggregate all attendance rows into one summary per (student, course) pair.
            // ReportingService's academic dashboard consumes this.
            var all = _repository.GetAll();

            return all
                .GroupBy(a => new { a.StudentID, a.CourseID })
                .Select(g =>
                {
                    var total = g.Count();
                    var present = g.Count(a => a.Status == "Present");
                    var absent = g.Count(a => a.Status == "Absent");
                    var pct = total == 0 ? 0 : (double)present / total * 100;

                    return new AttendanceSummaryDto
                    {
                        StudentID = g.Key.StudentID,
                        CourseID = g.Key.CourseID,
                        TotalClasses = total,
                        PresentCount = present,
                        AbsentCount = absent,
                        AttendancePercentage = Math.Round(pct, 2)
                    };
                })
                .ToList();
        }
    }
}
