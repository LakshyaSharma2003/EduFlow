using EduFlow.Shared.Contracts;
using EduFlow.Shared.Errors;
using GradingService.DTOs;
using GradingService.Models;
using GradingService.Repositories.Interfaces;
using GradingService.Services.Interfaces;

namespace GradingService.Services.Implementations
{
    /// <summary>
    /// Core grading logic: deterministic mark→letter conversion, GPA math,
    /// and the grade-change approval workflow.
    ///
    /// All rules here are deterministic per the design doc §9 (Assumptions):
    /// "enrollment, prerequisites, grading scales, and attendance thresholds
    /// are rule-based; predictive analytics deferred."
    /// </summary>
    public class GradingServiceImpl : IGradingService
    {
        private readonly IGradeRepository _grades;
        private readonly IGradeChangeRequestRepository _changeRequests;
        private readonly GradingService.Clients.StudentClient _studentClient;
        private readonly GradingService.Clients.AcademicClient _academicClient;

        // Fallback credit value used only when CourseCatalogService is unreachable.
        // Logged as a warning whenever it fires so operators can investigate.
        private const int FallbackCredits = 3;

        public GradingServiceImpl(
            IGradeRepository grades,
            IGradeChangeRequestRepository changeRequests,
            GradingService.Clients.StudentClient studentClient,
            GradingService.Clients.AcademicClient academicClient)
        {
            _grades = grades;
            _changeRequests = changeRequests;
            _studentClient = studentClient;
            _academicClient = academicClient;
        }

        // =========================================================
        //  Grade entry
        // =========================================================

        public async Task<GradeDto> RecordGradeAsync(CreateGradeDto dto, int recordedBy)
        {
            // Validate EnrollmentID exists in M2 StudentService.
            var enrolment = await _studentClient.GetEnrolmentAsync(dto.EnrollmentID);
            if (enrolment == null)
            {
                throw new NotFoundException(
                    "ENROLMENT_NOT_FOUND",
                    "Enrolment",
                    dto.EnrollmentID);
            }

            if (_grades.ExistsForEnrollment(dto.EnrollmentID))
            {
                throw new ConflictException(
                    "GRADE_ALREADY_RECORDED",
                    $"A grade for enrolment {dto.EnrollmentID} already exists. " +
                    $"Use the grade-change request workflow to amend it.");
            }

            var letter = MarksToLetter(dto.MarksObtained);

            var grade = new Grade
            {
                EnrollmentID = dto.EnrollmentID,
                MarksObtained = dto.MarksObtained,
                GradeLetter = letter,
                Semester = dto.Semester,
                RecordedByFK = recordedBy,
                RecordedAt = DateTime.UtcNow
            };

            await _grades.AddAsync(grade);

            return ToDto(grade);
        }

        public async Task<BulkGradeResult> RecordBulkGradesAsync(List<CreateGradeDto> records, int recordedBy)
        {
            var result = new BulkGradeResult();

            if (records == null || records.Count == 0)
                return result;

            // Pre-validation: collect distinct EnrollmentIDs and verify each
            // ONCE against M2 (not per row). A 500-row CSV with 100 unique
            // enrolments hits M2 100 times, not 500 times.
            var distinctEnrollmentIds = records.Select(r => r.EnrollmentID).Distinct().ToList();
            var validEnrollments = new HashSet<int>();

            foreach (var eid in distinctEnrollmentIds)
            {
                EnrolmentDto? enrolment = null;
                try
                {
                    enrolment = await _studentClient.GetEnrolmentAsync(eid);
                }
                catch (Exception)
                {
                    enrolment = null;
                }

                if (enrolment != null) validEnrollments.Add(eid);
            }

            foreach (var dto in records)
            {
                try
                {
                    if (!validEnrollments.Contains(dto.EnrollmentID))
                    {
                        result.Failures.Add(
                            $"EnrollmentID {dto.EnrollmentID}: enrolment not found in M2 (or M2 unreachable).");
                        continue;
                    }

                    if (_grades.ExistsForEnrollment(dto.EnrollmentID))
                    {
                        result.SkippedCount++;
                        continue;
                    }

                    var letter = MarksToLetter(dto.MarksObtained);
                    await _grades.AddAsync(new Grade
                    {
                        EnrollmentID = dto.EnrollmentID,
                        MarksObtained = dto.MarksObtained,
                        GradeLetter = letter,
                        Semester = dto.Semester,
                        RecordedByFK = recordedBy,
                        RecordedAt = DateTime.UtcNow
                    });

                    result.InsertedCount++;
                }
                catch (Exception ex)
                {
                    result.Failures.Add($"EnrollmentID {dto.EnrollmentID}: {ex.Message}");
                }
            }

            return result;
        }

        // =========================================================
        //  Reads
        // =========================================================

        public Grade? GetGrade(int gradeId)
            => _grades.GetById(gradeId);

        public Grade? GetGradeByEnrollment(int enrollmentId)
            => _grades.GetByEnrollmentId(enrollmentId);

        public IEnumerable<Grade> GetGradesBySemester(string semester)
            => _grades.GetBySemester(semester);

        // =========================================================
        //  GPA math
        // =========================================================

        /// <summary>
        /// Standard 10-point grading scale used by EduFlow.
        ///
        ///   95–100 → O  (10.0)
        ///   90–94  → A+ (9.5)
        ///   80–89  → A  (9.0)
        ///   70–79  → B+ (8.0)
        ///   60–69  → B  (7.0)
        ///   50–59  → C  (6.0)
        ///   40–49  → P  (5.0)
        ///   0–39   → F  (0.0)
        /// </summary>
        public string MarksToLetter(decimal marks)
        {
            if (marks < 0 || marks > 100)
                throw new ValidationException(
                    "INVALID_MARKS",
                    $"Marks must be between 0 and 100. Got {marks}.");

            return marks switch
            {
                >= 95m => "O",
                >= 90m => "A+",
                >= 80m => "A",
                >= 70m => "B+",
                >= 60m => "B",
                >= 50m => "C",
                >= 40m => "P",
                _ => "F"
            };
        }

        public decimal LetterToGradePoints(string gradeLetter)
        {
            return gradeLetter switch
            {
                "O" => 10.0m,
                "A+" => 9.5m,
                "A" => 9.0m,
                "B+" => 8.0m,
                "B" => 7.0m,
                "C" => 6.0m,
                "P" => 5.0m,
                "F" => 0.0m,
                "I" => 0.0m,   // Incomplete — treated as 0 until resolved
                "W" => 0.0m,   // Withdrawn — does not count toward GPA
                _ => 0.0m
            };
        }

        /// <summary>
        /// Computes semester GPA and cumulative GPA for a student using real
        /// credit values fetched from CourseCatalogService (M3).
        ///
        /// Precision note: each grade row is projected to (gradePoints, credits)
        /// exactly once. Raw weighted sums are carried through to the cumulative
        /// calculation — rounding is applied only at the very end of each
        /// aggregation so that earlier Math.Round calls cannot accumulate error
        /// across multiple semesters.
        /// </summary>
        public async Task<StudentGpaSummaryDto> ComputeGpaForStudentAsync(
            int studentId,
            IEnumerable<int> enrollmentIds)
        {
            var enrollIds = enrollmentIds?.ToList() ?? new List<int>();
            var grades = _grades.GetByStudentEnrollmentIds(enrollIds).ToList();

            // Exclude Withdrawn ("W") and Incomplete ("I") from GPA calculation.
            var counted = grades
                .Where(g => g.GradeLetter != "W" && g.GradeLetter != "I")
                .ToList();

            // ── Step 1: build EnrollmentID → CourseID map via StudentService (M2) ──
            //
            // Fetch all enrolments for this student in one call and index by EnrollmentID.
            // O(1) lookups for every grade row instead of one HTTP call per grade.

            var enrollmentToCourseId = new Dictionary<int, int>();

            if (enrollIds.Count > 0)
            {
                var enrolments = await _studentClient.GetEnrolmentsForStudentAsync(studentId);

                var enrollIdSet = new HashSet<int>(enrollIds);
                foreach (var e in enrolments)
                {
                    if (enrollIdSet.Contains(e.EnrollID))
                        enrollmentToCourseId[e.EnrollID] = e.CourseID;
                }
            }

            // ── Step 2: fetch credits for each distinct CourseID from M3 ──
            //
            // One HTTP call per unique course, not one per grade row.

            var distinctCourseIds = enrollmentToCourseId.Values.Distinct().ToList();
            var courseCredits = new Dictionary<int, int>(); // CourseID → credits

            foreach (var courseId in distinctCourseIds)
            {
                var course = await _academicClient.GetCourseAsync(courseId);

                if (course != null && course.Credits > 0)
                {
                    courseCredits[courseId] = course.Credits;
                }
                else
                {
                    Serilog.Log.Warning(
                        "CourseCatalogService could not supply credits for CourseID {CourseID} " +
                        "(student {StudentID}). Using fallback of {Fallback} credits. " +
                        "GPA for this student may be inaccurate until M3 is available.",
                        courseId, studentId, FallbackCredits);

                    courseCredits[courseId] = FallbackCredits;
                }
            }

            // ── Step 3: project each grade to (gradePoints, credits) exactly once ──
            //
            // Materialising the projection here means each grade row's credits are
            // resolved once, not twice (the previous version called GetCreditsForGrade
            // inside both group.Sum calls — redundant dictionary lookups).

            var projectedGrades = counted
                .Select(g =>
                {
                    int credits;
                    if (!enrollmentToCourseId.TryGetValue(g.EnrollmentID, out var courseId))
                    {
                        Serilog.Log.Warning(
                            "No CourseID mapping found for EnrollmentID {EnrollmentID} " +
                            "(student {StudentID}). Using fallback credits.",
                            g.EnrollmentID, studentId);
                        credits = FallbackCredits;
                    }
                    else
                    {
                        credits = courseCredits.TryGetValue(courseId, out var c) ? c : FallbackCredits;
                    }

                    return new
                    {
                        g.Semester,
                        GradePoints = LetterToGradePoints(g.GradeLetter),
                        Credits = credits
                    };
                })
                .ToList();

            // ── Step 4: compute per-semester GPA ──
            //
            // Formula: SGPA = Σ(Grade Points × Credits) / Total Credits  (per semester)
            //
            // Two values are kept per semester:
            //   SemesterGPA      — rounded to 2 dp, returned in the DTO for display.
            //   UnroundedSemGpa  — exact decimal, used only when computing CGPA so that
            //                      the CGPA formula can use the precise SGPA value rather
            //                      than a value that was already truncated.

            var perSemesterRaw = projectedGrades
                .GroupBy(p => p.Semester)
                .Select(group =>
                {
                    var totalCredits = group.Sum(p => p.Credits);
                    var weightedSum = group.Sum(p => p.GradePoints * p.Credits);

                    // SGPA = Σ(Grade Points × Credits) / Total Credits
                    var unroundedSgpa = totalCredits == 0 ? 0m : weightedSum / totalCredits;
                    var semGpa = Math.Round(unroundedSgpa, 2);

                    return new
                    {
                        Semester = group.Key,
                        CoursesCount = group.Count(),
                        TotalCredits = totalCredits,
                        SemesterGPA = semGpa,
                        UnroundedSemGpa = unroundedSgpa   // exact value — used for CGPA only
                    };
                })
                .OrderBy(s => s.Semester)
                .ToList();

            // ── Step 5: cumulative GPA ──
            //
            // Formula: CGPA = Σ(SGPA × Credits) / Total Credits
            //
            // UnroundedSemGpa is used here instead of the display-rounded SemesterGPA.
            // Both express the same formula — the difference is that using the rounded
            // value first (e.g. 8.58 instead of 8.575) then multiplying by credits
            // introduces a small error per semester that compounds across many semesters.
            // Using the unrounded SGPA means the multiplication is exact, so rounding
            // only happens once at the very end.

            var totalCumCredits = perSemesterRaw.Sum(s => s.TotalCredits);
            var cgpaWeightedSum = perSemesterRaw.Sum(s => s.UnroundedSemGpa * s.TotalCredits);
            var cumulative = totalCumCredits == 0
                ? 0m
                : Math.Round(cgpaWeightedSum / totalCumCredits, 2);

            var perSemester = perSemesterRaw
                .Select(s => new SemesterGpaDto
                {
                    Semester = s.Semester,
                    CoursesCount = s.CoursesCount,
                    TotalCredits = s.TotalCredits,
                    SemesterGPA = s.SemesterGPA
                })
                .ToList();

            return new StudentGpaSummaryDto
            {
                StudentID = studentId,
                CumulativeGPA = cumulative,
                TotalCoursesGraded = counted.Count,
                TotalCredits = totalCumCredits,
                BySemester = perSemester
            };
        }

        // =========================================================
        //  Grade-change workflow
        // =========================================================

        public async Task<GradeChangeRequest> SubmitChangeRequestAsync(
            CreateGradeChangeRequestDto dto,
            int requestedBy)
        {
            var grade = _grades.GetById(dto.GradeID)
                ?? throw new NotFoundException("GRADE_NOT_FOUND", "Grade", dto.GradeID);

            var newLetter = MarksToLetter(dto.NewMarks);

            if (grade.MarksObtained == dto.NewMarks)
            {
                throw new ValidationException(
                    "NO_CHANGE_PROPOSED",
                    "The new marks are identical to the existing marks. " +
                    "Submit a request only when there is a real change to make.");
            }

            var request = new GradeChangeRequest
            {
                GradeID = dto.GradeID,
                OldMarks = grade.MarksObtained,
                OldGradeLetter = grade.GradeLetter,
                NewMarks = dto.NewMarks,
                NewGradeLetter = newLetter,
                Reason = dto.Reason,
                RequestedByFK = requestedBy,
                RequestedAt = DateTime.UtcNow,
                Status = "Pending"
            };

            await _changeRequests.AddAsync(request);
            return request;
        }

        public async Task<GradeChangeRequest> DecideChangeRequestAsync(
            int requestId,
            GradeChangeDecisionDto decision,
            int decidedBy)
        {
            var request = _changeRequests.GetById(requestId)
                ?? throw new NotFoundException("CHANGE_REQUEST_NOT_FOUND", "GradeChangeRequest", requestId);

            if (request.Status != "Pending")
            {
                throw new ConflictException(
                    "CHANGE_REQUEST_ALREADY_DECIDED",
                    $"This request was already {request.Status.ToLower()} on {request.DecidedAt:u}.");
            }

            request.Status = decision.Decision; // Approved | Rejected
            request.DecidedByFK = decidedBy;
            request.DecidedAt = DateTime.UtcNow;
            request.DecisionComment = decision.Comment;

            if (decision.Decision == "Approved")
            {
                var grade = _grades.GetById(request.GradeID)
                    ?? throw new NotFoundException("GRADE_NOT_FOUND", "Grade", request.GradeID);

                grade.MarksObtained = request.NewMarks;
                grade.GradeLetter = request.NewGradeLetter;
                // RecordedAt is intentionally NOT updated — it is the original submission
                // timestamp and forms part of the immutable audit trail.
                // The GradeChangeRequest row records when the amendment was made.
                await _grades.UpdateAsync(grade);
            }

            await _changeRequests.UpdateAsync(request);
            return request;
        }

        public IEnumerable<GradeChangeRequest> GetPendingChangeRequests()
            => _changeRequests.GetPending();

        public IEnumerable<GradeChangeRequest> GetAllChangeRequests()
            => _changeRequests.GetAll();

        public IEnumerable<GradeChangeRequest> GetChangeRequestsForGrade(int gradeId)
            => _changeRequests.GetByGradeId(gradeId);

        // =========================================================
        //  Aggregated summary (consumed by M8 ReportingService)
        // =========================================================

        public IEnumerable<GradeBucketSummaryDto> GetGradeSummary()
        {
            var all = _grades.GetAll();

            return all
                .GroupBy(g => new { g.Semester, g.GradeLetter })
                .Select(group =>
                {
                    var count = group.Count();
                    var sum = group.Sum(g => g.MarksObtained);
                    var avg = count == 0 ? 0m : Math.Round(sum / count, 2);

                    return new GradeBucketSummaryDto
                    {
                        Semester = group.Key.Semester,
                        GradeLetter = group.Key.GradeLetter,
                        Count = count,
                        AverageMarks = avg
                    };
                })
                .OrderBy(b => b.Semester)
                .ThenBy(b => b.GradeLetter)
                .ToList();
        }

        // =========================================================
        //  Helpers
        // =========================================================

        private static GradeDto ToDto(Grade g) => new()
        {
            GradeID = g.GradeID,
            EnrollmentID = g.EnrollmentID,
            MarksObtained = g.MarksObtained,
            GradeLetter = g.GradeLetter,
            Semester = g.Semester,
            RecordedByFK = g.RecordedByFK,
            RecordedAt = g.RecordedAt
        };
    }
}
