using EduFlow.Shared.Contracts;
using Microsoft.Extensions.Logging;
using ReportingService.Clients;
using ReportingService.Models;
using ReportingService.Repositories.Interfaces;
using ReportingService.Services.Interfaces;

namespace ReportingService.Services.Implementations
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _reportRepo;
        private readonly IdentityClient _identityClient;
        private readonly AttendanceClient _attendanceClient;
        private readonly GradingClient _gradingClient;
        private readonly FinanceClient _financeClient;
        private readonly StudentClient _studentClient;
        private readonly ILogger<ReportService> _logger;

        public ReportService(
            IReportRepository reportRepo,
            IdentityClient identityClient,
            AttendanceClient attendanceClient,
            GradingClient gradingClient,
            FinanceClient financeClient,
            StudentClient studentClient,
            ILogger<ReportService> logger)
        {
            _reportRepo = reportRepo;
            _identityClient = identityClient;
            _attendanceClient = attendanceClient;
            _gradingClient = gradingClient;
            _financeClient = financeClient;
            _studentClient = studentClient;
            _logger = logger;
        }

        // =============================================
        //  CRUD
        // =============================================
        public async Task<IEnumerable<Report>> GetAllAsync()
            => await _reportRepo.GetAllAsync();

        public async Task<Report?> GetByIdAsync(int id)
            => await _reportRepo.GetByIdAsync(id);

        public async Task<IEnumerable<Report>> GetByScopeAsync(string scope)
            => await _reportRepo.GetByScopeAsync(scope);

        public async Task<Report> CreateAsync(Report report)
            => await _reportRepo.CreateAsync(report);

        public async Task UpdateAsync(Report report)
            => await _reportRepo.UpdateAsync(report);

        public async Task DeleteAsync(int id)
            => await _reportRepo.DeleteAsync(id);

        public async Task<bool> ExistsAsync(int id)
            => await _reportRepo.ExistsAsync(id);

        // =============================================
        //  DASHBOARDS — graceful degradation
        //
        //  Each cross-service call is wrapped so that a single failing
        //  upstream returns zeros for that section instead of failing the
        //  whole dashboard. ExceptionMiddleware would otherwise convert
        //  HttpRequestException into a 503, which is too aggressive when
        //  the user could still see partial data.
        // =============================================

        public async Task<object> GetEnrollmentDashboardAsync()
        {
            var allUsers = await SafeCallAsync(
                () => _identityClient.GetAllUsersAsync(),
                "IdentityService.GetAllUsers");

            var studentUsers = await SafeCallAsync(
                () => _identityClient.GetUsersByRoleAsync("Student"),
                "IdentityService.GetStudents");

            // M2 StudentService — real student rows (with DepartmentID) and enrolments.
            var students = await SafeCallAsync(
                () => _studentClient.GetAllStudentsAsync(),
                "StudentService.GetAllStudents");

            var enrolments = await SafeCallAsync(
                () => _studentClient.GetAllEnrolmentsAsync(),
                "StudentService.GetAllEnrolments");

            // Availability flags: a service is "available" if it answered without
            // an exception. An empty list from a healthy service still counts as
            // available — checking .Any() would lie when the system is genuinely
            // empty (no students yet on a fresh deployment).
            //
            // SafeCallAsync logs warnings on failure, so we can't easily tell
            // "real empty" from "failed and degraded" without changing the helper.
            // Pragmatic heuristic: if the M1 list is non-empty but the M2 list is
            // empty, treat M2 as degraded. Same for enrolments.
            var identityAvailable = allUsers.Any() || studentUsers.Any();
            var studentServiceAvailable =
                !identityAvailable                 // can't tell — assume healthy
                || studentUsers.Count == 0         // no students in M1 → empty M2 expected
                || students.Count > 0;             // M2 returned data → definitely healthy

            return new
            {
                // User-level (from M1)
                TotalUsers       = allUsers.Count,
                TotalStudents    = studentUsers.Count,
                ActiveStudents   = studentUsers.Count(s => s.Status == "Active"),
                StudentsByStatus = studentUsers
                    .GroupBy(s => s.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToList(),

                // Student-level (from M2)
                StudentRecordCount   = students.Count,
                StudentsByDepartment = students
                    .GroupBy(s => s.DepartmentID)
                    .Select(g => new { DepartmentID = g.Key, Count = g.Count() })
                    .OrderBy(x => x.DepartmentID)
                    .ToList(),

                // Enrolment-level (from M2)
                TotalEnrolments   = enrolments.Count,
                ActiveEnrolments  = enrolments.Count(e => e.Status == "Active"),
                EnrolmentsBySemester = enrolments
                    .GroupBy(e => e.Semester)
                    .Select(g => new { Semester = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Semester)
                    .ToList(),

                // Availability flags — frontend can show banners for partial data
                IdentityServiceAvailable = identityAvailable,
                StudentServiceAvailable  = studentServiceAvailable
            };
        }

        public async Task<object> GetAcademicDashboardAsync()
        {
            var attendance = await SafeCallAsync(
                () => _attendanceClient.GetAttendanceSummaryAsync(),
                "AttendanceService.GetSummary");

            var grades = await SafeCallAsync(
                () => _gradingClient.GetGradeSummaryAsync(),
                "GradingService.GetGradeSummary");

            return new
            {
                // Attendance
                AverageAttendance = attendance.Any()
                                           ? Math.Round(attendance.Average(a => a.AttendancePercentage), 2)
                                           : 0,
                LowAttendanceCount = attendance.Count(a => a.AttendancePercentage < 75),
                StudentsTracked = attendance.Select(a => a.StudentID).Distinct().Count(),
                CoursesTracked = attendance.Select(a => a.CourseID).Distinct().Count(),

                // Grades — totals across ALL semesters
                TotalGradesRecorded = grades.Sum(g => g.Count),
                AverageMarks = grades.Any()
                                           ? Math.Round(
                                                 grades.Sum(g => g.AverageMarks * g.Count) /
                                                 grades.Sum(g => g.Count), 2)
                                           : 0m,
                GradeDistribution = grades
                                           .GroupBy(g => g.GradeLetter)
                                           .Select(grp => new
                                           {
                                               Letter = grp.Key,
                                               Count = grp.Sum(x => x.Count)
                                           })
                                           .OrderBy(x => x.Letter)
                                           .ToList(),

                // Grades — per-semester breakdown
                GradesBySemester = grades
                                           .GroupBy(g => g.Semester)
                                           .Select(semGroup => new
                                           {
                                               Semester = semGroup.Key,
                                               TotalGrades = semGroup.Sum(g => g.Count),
                                               AverageMarks = Math.Round(
                                                                  semGroup.Sum(g => g.AverageMarks * g.Count) /
                                                                  semGroup.Sum(g => g.Count), 2),
                                               Distribution = semGroup
                                                                  .GroupBy(g => g.GradeLetter)
                                                                  .Select(letterGroup => new
                                                                  {
                                                                      Letter = letterGroup.Key,
                                                                      Count = letterGroup.Sum(x => x.Count)
                                                                  })
                                                                  .OrderBy(x => x.Letter)
                                                                  .ToList()
                                           })
                                           .OrderByDescending(x => x.Semester)
                                           .ToList(),

                // Availability flags
                AttendanceServiceAvailable = attendance.Any(),
                GradingServiceAvailable = grades.Any()
            };
        }

        public async Task<object> GetFinanceDashboardAsync()
        {
            // Calls M4 FinanceService /api/finance/summary with JWT pass-through.
            // SafeCallSingleAsync ensures a single upstream failure returns null,
            // so the dashboard renders with FinanceServiceAvailable = false instead of 500.
            var summary = await SafeCallSingleAsync(
                () => _financeClient.GetFinanceSummaryAsync(),
                "FinanceService.GetFinanceSummary");

            if (summary == null)
            {
                return new
                {
                    TotalInvoiced            = 0m,
                    TotalCollected           = 0m,
                    TotalOutstanding         = 0m,
                    TotalRefunded            = 0m,
                    TotalScholarshipAwarded  = 0m,
                    InvoiceCount             = 0,
                    PaidInvoiceCount         = 0,
                    OverdueInvoiceCount      = 0,
                    Currency                 = "INR",
                    ByStatus                 = new List<InvoiceStatusBucketDto>(),
                    FinanceServiceAvailable  = false
                };
            }

            return new
            {
                summary.TotalInvoiced,
                summary.TotalCollected,
                summary.TotalOutstanding,
                summary.TotalRefunded,
                summary.TotalScholarshipAwarded,
                summary.InvoiceCount,
                summary.PaidInvoiceCount,
                summary.OverdueInvoiceCount,
                summary.Currency,
                summary.ByStatus,
                FinanceServiceAvailable = true
            };
        }

        // =============================================
        //  Helper — wraps a cross-service call so that a single failure
        //  doesn't kill the whole dashboard. Returns an empty list on
        //  HttpRequestException, TaskCanceledException, or anything else.
        // =============================================
        private async Task<List<T>> SafeCallAsync<T>(
            Func<Task<List<T>>> call,
            string description)
        {
            try
            {
                return await call();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("Upstream call '{Description}' failed: {Message}",
                    description, ex.Message);
                return new List<T>();
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning("Upstream call '{Description}' timed out: {Message}",
                    description, ex.Message);
                return new List<T>();
            }
            catch (Exception ex)
            {
                // Catch-all — log loudly because we don't expect this
                _logger.LogError(ex, "Unexpected error in upstream call '{Description}'", description);
                return new List<T>();
            }
        }

        // Same as SafeCallAsync but for upstream calls that return a single
        // object (or null) instead of a list. Returns null on failure so the
        // caller can render a "service unavailable" view instead of 500.
        private async Task<T?> SafeCallSingleAsync<T>(
            Func<Task<T?>> call,
            string description) where T : class
        {
            try
            {
                return await call();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("Upstream call '{Description}' failed: {Message}",
                    description, ex.Message);
                return null;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning("Upstream call '{Description}' timed out: {Message}",
                    description, ex.Message);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in upstream call '{Description}'", description);
                return null;
            }
        }
    }
}
