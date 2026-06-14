using AttendanceTracking.Clients;
using AttendanceTracking.DTOs;
using AttendanceTracking.Services.Interfaces;
using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AttendanceTracking.Controllers
{
    [ApiController]
    [Route("api/attendance")]
    [Authorize]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly StudentClient _studentClient;
        private readonly AuditClient _audit;

        public AttendanceController(
            IAttendanceService service,
            StudentClient studentClient,
            AuditClient audit)
        {
            _service = service;
            _studentClient = studentClient;
            _audit = audit;
        }

        // =============================================
        //  POST: api/attendance
        //  Faculty records attendance for one student in one class.
        //  RecordedBy is derived from JWT — never trust the client.
        // =============================================
        [HttpPost]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Record([FromBody] CreateAttendanceDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var recordedBy = User.GetUserId();
            await _service.RecordAttendanceAsync(dto, recordedBy);

            await _audit.LogAsync(recordedBy, AuditActions.AttendanceRecorded, "Attendance", null,
                $"Attendance recorded: StudentID {dto.StudentID}, CourseID {dto.CourseID}, Date {dto.Date:yyyy-MM-dd}, Status {dto.Status}");

            return Ok(new { message = "Attendance recorded successfully." });
        }

        // =============================================
        //  POST: api/attendance/bulk
        //  Faculty uploads multiple records at once (CSV import flow).
        //  Pre-validates distinct StudentIDs against M2 and CourseIDs against
        //  M5 once each, then per-row validates and inserts. Returns an
        //  inserted/skipped/failures summary so the importer can show the
        //  caller which rows didn't land.
        // =============================================
        [HttpPost("bulk")]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> BulkUpload([FromBody] BulkAttendanceDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var recordedBy = User.GetUserId();
            var result = await _service.RecordBulkAttendanceAsync(dto.Records, recordedBy);

            await _audit.LogAsync(recordedBy, AuditActions.AttendanceBulk, "Attendance", null,
                $"Bulk attendance upload: {result.InsertedCount} inserted, {result.SkippedCount} skipped, {result.Failures.Count} failed");

            return Ok(new
            {
                message = "Bulk attendance upload processed.",
                inserted = result.InsertedCount,
                skipped = result.SkippedCount,
                failures = result.Failures
            });
        }

        // =============================================
        //  GET: api/attendance/student/{studentId}
        //  All attendance for a single student.
        //  Faculty/Admin/Registrar can view any student. A Student may view
        //  ONLY their own attendance — we resolve their StudentID from M2
        //  via /api/student/me and reject if it doesn't match the path.
        // =============================================
        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            var isPrivileged = User.IsInRole("Faculty")
                            || User.IsInRole("Administrator")
                            || User.IsInRole("Registrar");

            if (!isPrivileged)
            {
                // Non-privileged caller must be a Student viewing themselves.
                // Resolve their own StudentID by asking M2 with JWT pass-through.
                var ownStudentId = await _studentClient.GetMyStudentIdAsync();

                if (ownStudentId == null)
                {
                    // Either the JWT isn't a Student, or M2 is unavailable, or
                    // no student profile is linked. Fail closed in all cases —
                    // we cannot verify ownership.
                    throw new ForbiddenException(
                        "CANNOT_VERIFY_STUDENT_IDENTITY",
                        "Unable to confirm your student profile. Contact the registrar.");
                }

                if (ownStudentId.Value != studentId)
                {
                    throw new ForbiddenException(
                        "CROSS_STUDENT_ACCESS",
                        "You may only view your own attendance.");
                }
            }

            return Ok(_service.GetByStudent(studentId));
        }

        // =============================================
        //  GET: api/attendance/course/{courseId}
        //  All attendance for a single course.
        // =============================================
        [HttpGet("course/{courseId:int}")]
        [Authorize(Roles = "Faculty,Administrator,Registrar")]
        public IActionResult GetByCourse(int courseId)
            => Ok(_service.GetByCourse(courseId));

        // =============================================
        //  GET: api/attendance/daterange?from=...&to=...
        // =============================================
        [HttpGet("daterange")]
        [Authorize(Roles = "Faculty,Administrator,Registrar")]
        public IActionResult GetByDateRange([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            if (from > to)
            {
                throw new ValidationException(
                    "INVALID_DATE_RANGE",
                    "'from' date must be on or before 'to' date.");
            }

            return Ok(_service.GetByDateRange(from, to));
        }

        // =============================================
        //  GET: api/attendance/percentage?studentId=...&courseId=...
        //  Single student/course attendance percentage.
        // =============================================
        [HttpGet("percentage")]
        public IActionResult GetPercentage([FromQuery] int studentId, [FromQuery] int courseId)
        {
            var percentage = _service.GetAttendancePercentage(studentId, courseId);
            return Ok(new
            {
                studentId,
                courseId,
                percentage = Math.Round(percentage, 2)
            });
        }

        // =============================================
        //  GET: api/attendance/alert?studentId=...&courseId=...&threshold=75
        //  Returns whether the student is below an attendance threshold.
        // =============================================
        [HttpGet("alert")]
        [Authorize(Roles = "Faculty,Administrator,Registrar")]
        public IActionResult LowAttendanceAlert(
            [FromQuery] int studentId,
            [FromQuery] int courseId,
            [FromQuery] double threshold = 75)
        {
            bool isLow = _service.IsBelowThreshold(studentId, courseId, threshold);
            return Ok(new
            {
                studentId,
                courseId,
                threshold,
                isBelowThreshold = isLow
            });
        }

        // =============================================
        //  GET: api/attendance/summary
        //  Aggregated summary across all students/courses.
        //  Consumed by ReportingService for the academic dashboard.
        //  Restricted to privileged roles — this is system-wide data.
        // =============================================
        [HttpGet("summary")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,Faculty")]
        public IActionResult GetSummary()
            => Ok(_service.GetAttendanceSummary());

        // =============================================
        //  Helper — converts ModelState errors into ApiErrorResponse.Errors shape
        // =============================================
        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
        {
            return modelState
                .Where(kvp => kvp.Value!.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
        }
    }
}
