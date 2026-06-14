using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using GradingService.Clients;
using GradingService.DTOs;
using GradingService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GradingService.Controllers
{
    [ApiController]
    [Route("api/grades")]
    [Authorize]
    public class GradesController : ControllerBase
    {
        private readonly IGradingService _service;
        private readonly StudentClient _studentClient;
        private readonly AuditClient _audit;

        public GradesController(
            IGradingService service,
            StudentClient studentClient,
            AuditClient audit)
        {
            _service = service;
            _studentClient = studentClient;
            _audit = audit;
        }

        // Privileged roles short-circuit the auth-by-self check.
        private bool CallerIsPrivileged() =>
            User.IsInRole("Faculty")
            || User.IsInRole("Administrator")
            || User.IsInRole("Registrar")
            || User.IsInRole("DepartmentHead")
            || User.IsInRole("ComplianceOfficer");

        // Throws ForbiddenException when the caller is not privileged AND
        // their resolved StudentID doesn't match expectedStudentId. Fails closed
        // (i.e. throws) when M2 is unreachable or the caller isn't a Student.
        private async Task EnsureCallerOwnsStudentAsync(int expectedStudentId)
        {
            if (CallerIsPrivileged()) return;

            var ownStudentId = await _studentClient.GetMyStudentIdAsync();
            if (ownStudentId == null)
            {
                throw new ForbiddenException(
                    "CANNOT_VERIFY_STUDENT_IDENTITY",
                    "Unable to confirm your student profile. Contact the registrar.");
            }

            if (ownStudentId.Value != expectedStudentId)
            {
                throw new ForbiddenException(
                    "CROSS_STUDENT_ACCESS",
                    "You may only view your own grades.");
            }
        }

        // =========================================================
        //  POST: api/grades
        //  Faculty records a grade for one enrolment.
        // =========================================================
        [HttpPost]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Record([FromBody] CreateGradeDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var recordedBy = User.GetUserId();
            var grade = await _service.RecordGradeAsync(dto, recordedBy);

            await _audit.LogAsync(recordedBy, AuditActions.GradeRecorded, "Grade", grade.GradeID,
                $"Grade recorded: EnrollmentID {dto.EnrollmentID}, Marks {dto.MarksObtained}, Letter {grade.GradeLetter}, Semester {dto.Semester}");

            return CreatedAtAction(nameof(GetById),
                new { id = grade.GradeID },
                new { message = "Grade recorded successfully.", grade });
        }

        // =========================================================
        //  POST: api/grades/bulk
        //  Faculty uploads multiple grades at once (CSV import flow).
        //  Pre-validates distinct EnrollmentIDs against M2 once, then per-row
        //  validates and inserts. Returns an inserted/skipped/failures summary.
        // =========================================================
        [HttpPost("bulk")]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> BulkUpload([FromBody] BulkGradeDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var recordedBy = User.GetUserId();
            var result = await _service.RecordBulkGradesAsync(dto.Records, recordedBy);

            await _audit.LogAsync(recordedBy, AuditActions.GradeBulk, "Grade", null,
                $"Bulk grade upload: {result.InsertedCount} inserted, {result.SkippedCount} skipped, {result.Failures.Count} failed");

            return Ok(new
            {
                message = "Bulk grade upload processed.",
                inserted = result.InsertedCount,
                skipped = result.SkippedCount,
                failures = result.Failures
            });
        }

        // =========================================================
        //  GET: api/grades/{id}
        //  Privileged roles see any grade. A Student may view ONLY their own —
        //  resolved by fetching the grade, looking up its enrolment in M2, and
        //  comparing the enrolment's StudentID with the caller's own StudentID.
        // =========================================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var grade = _service.GetGrade(id);
            if (grade == null)
                throw new NotFoundException("GRADE_NOT_FOUND", "Grade", id);

            if (!CallerIsPrivileged())
            {
                // Resolve the grade's owner via M2: enrolment → StudentID.
                var enrolment = await _studentClient.GetEnrolmentAsync(grade.EnrollmentID);
                if (enrolment == null)
                {
                    throw new ForbiddenException(
                        "CANNOT_VERIFY_GRADE_OWNERSHIP",
                        "Unable to verify ownership of this grade. Try again later.");
                }

                await EnsureCallerOwnsStudentAsync(enrolment.StudentID);
            }

            return Ok(grade);
        }

        // =========================================================
        //  GET: api/grades/enrolment/{enrollmentId}
        //  Privileged roles see any. A Student may view ONLY the grade for
        //  their own enrolment — we ask M2 for the enrolment's StudentID and
        //  compare to the caller's own StudentID.
        // =========================================================
        [HttpGet("enrolment/{enrollmentId:int}")]
        public async Task<IActionResult> GetByEnrollment(int enrollmentId)
        {
            if (!CallerIsPrivileged())
            {
                var enrolment = await _studentClient.GetEnrolmentAsync(enrollmentId);
                if (enrolment == null)
                {
                    // Either M2 is down or the enrolment doesn't exist. Fail
                    // closed — without M2 we cannot verify ownership.
                    throw new ForbiddenException(
                        "CANNOT_VERIFY_ENROLMENT_OWNERSHIP",
                        "Unable to verify ownership of this enrolment. Try again later.");
                }

                await EnsureCallerOwnsStudentAsync(enrolment.StudentID);
            }

            var grade = _service.GetGradeByEnrollment(enrollmentId);
            if (grade == null)
                throw new NotFoundException(
                    "GRADE_NOT_FOUND",
                    "Grade not found",
                    $"No grade has been recorded for enrolment {enrollmentId}.");
            return Ok(grade);
        }

        //  GET: api/grades/semester/{semester}
        //  e.g. /api/grades/semester/Semester%201

        [HttpGet("semester/{semester}")]
        [Authorize(Roles = "Faculty,Administrator,Registrar,DepartmentHead")]
        public IActionResult GetBySemester(string semester)
            => Ok(_service.GetGradesBySemester(semester));

        // =========================================================
        //  GET: api/grades/gpa/{studentId}?enrollments=1,2,3
        //  Compute GPA for a student. Caller passes in EnrollmentIDs
        //  (resolved from M2 StudentService) since we don't store
        //  the EnrollmentID→CourseID mapping ourselves.
        //
        //  The service now fetches real course credits from M3
        //  (CourseCatalogService) and falls back to 3 credits only
        //  when M3 is unreachable.
        // =========================================================
        [HttpGet("gpa/{studentId:int}")]
        public async Task<IActionResult> GetGpa(
            int studentId,
            [FromQuery] string? enrollments = null)
        {
            // Privileged roles see any student's GPA.
            // A Student may request only their own GPA — verified via M2 /me.
            await EnsureCallerOwnsStudentAsync(studentId);

            var ids = ParseIds(enrollments);

            var summary = await _service.ComputeGpaForStudentAsync(studentId, ids);

            return Ok(summary);
        }

        // =========================================================
        //  Helpers
        // =========================================================
        private static List<int> ParseIds(string? csv)
        {
            if (string.IsNullOrWhiteSpace(csv)) return new List<int>();
            return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                      .Select(s => int.TryParse(s, out var n) ? n : 0)
                      .Where(n => n > 0)
                      .ToList();
        }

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
