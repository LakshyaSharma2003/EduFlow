using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StudentService.DTOs;
using StudentService.Services.Interfaces;

namespace StudentService.Controllers
{
    [ApiController]
    [Route("api/enrollment")]
    [Authorize]
    public class EnrollmentController : ControllerBase
    {
        private readonly IEnrollmentService _enrollmentService;
        private readonly IStudentService _studentService;
        private readonly AuditClient _audit;
        private readonly ILogger<EnrollmentController> _logger;
        private readonly IConfiguration _configuration;

        public EnrollmentController(
            IEnrollmentService enrollmentService,
            IStudentService studentService,
            AuditClient audit,
            ILogger<EnrollmentController> logger,
            IConfiguration configuration)
        {
            _enrollmentService = enrollmentService;
            _studentService = studentService;
            _audit = audit;
            _logger = logger;
            _configuration = configuration;
        }

        private int CurrentUserID => User.GetUserId();

        // =============================================
        //  GET: api/enrollment
        //  Registrar, DepartmentHead, Administrator
        // =============================================
        [HttpGet]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public async Task<IActionResult> GetAllEnrollments()
        {
            var enrollments = await _enrollmentService.GetAllEnrollmentsAsync();
            return Ok(enrollments);
        }

        // =============================================
        //  GET: api/enrollment/{id}
        //  Registrar/Admin see any. Student sees only their own.
        // =============================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEnrollment(int id)
        {
            var enrollment = await _enrollmentService.GetEnrollmentByIdAsync(id);
            if (enrollment == null)
                throw new NotFoundException("ENROLLMENT_NOT_FOUND", "Enrollment", id);

            var isPrivileged = User.IsInRole("Registrar") ||
                               User.IsInRole("DepartmentHead") ||
                               User.IsInRole("Administrator") ||
                               User.IsInRole("Faculty");

            if (!isPrivileged)
            {
                var ownProfile = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (ownProfile == null || ownProfile.StudentID != enrollment.StudentID)
                {
                    throw new ForbiddenException(
                        "CROSS_ENROLLMENT_ACCESS",
                        "You may only view your own enrollments.");
                }
            }

            return Ok(enrollment);
        }

        // =============================================
        //  GET: api/enrollment/student/{studentId}
        //  Student can only query their own StudentID.
        // =============================================
        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            var isPrivileged = User.IsInRole("Registrar") ||
                               User.IsInRole("DepartmentHead") ||
                               User.IsInRole("Administrator");

            if (!isPrivileged)
            {
                var own = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (own == null || own.StudentID != studentId)
                {
                    throw new ForbiddenException(
                        "CROSS_STUDENT_ACCESS",
                        "You may only view your own enrollments.");
                }
            }

            var enrollments = await _enrollmentService.GetEnrollmentsByStudentAsync(studentId);
            return Ok(enrollments);
        }

        // =============================================
        //  GET: api/enrollment/student/{studentId}/semester/{semester}
        // =============================================
        [HttpGet("student/{studentId:int}/semester/{semester}")]
        public async Task<IActionResult> GetByStudentAndSemester(int studentId, string semester)
        {
            var isPrivileged = User.IsInRole("Registrar") ||
                               User.IsInRole("DepartmentHead") ||
                               User.IsInRole("Administrator");

            if (!isPrivileged)
            {
                var own = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (own == null || own.StudentID != studentId)
                {
                    throw new ForbiddenException(
                        "CROSS_STUDENT_ACCESS",
                        "You may only view your own enrollments.");
                }
            }

            var enrollments = await _enrollmentService
                .GetEnrollmentsByStudentAndSemesterAsync(studentId, semester);
            return Ok(enrollments);
        }

        // =============================================
        //  GET: api/enrollment/course/{courseId}
        //  Registrar, Faculty, DepartmentHead, Administrator
        // =============================================
        [HttpGet("course/{courseId:int}")]
        [Authorize(Roles = "Registrar,Faculty,DepartmentHead,Administrator")]
        public async Task<IActionResult> GetByCourse(int courseId)
        {
            var enrollments = await _enrollmentService.GetEnrollmentsByCourseAsync(courseId);
            return Ok(enrollments);
        }

        // =============================================
        //  GET: api/enrollment/semester/{semester}
        //  Registrar, DepartmentHead, Administrator
        // =============================================
        [HttpGet("semester/{semester}")]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public async Task<IActionResult> GetBySemester(string semester)
        {
            var enrollments = await _enrollmentService.GetEnrollmentsBySemesterAsync(semester);
            return Ok(enrollments);
        }

        // =============================================
        //  POST: api/enrollment
        //  Registrar or Administrator — single enrollment
        // =============================================
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> EnrollStudent([FromBody] CreateEnrollmentDTO dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var (success, message, data) = await _enrollmentService.EnrollStudentAsync(dto);

            if (!success)
            {
                if (message.Contains("already enrolled", StringComparison.OrdinalIgnoreCase))
                    throw new ConflictException("ENROLLMENT_CONFLICT", message);

                throw new ValidationException("ENROLLMENT_INVALID", message);
            }

            _logger.LogInformation(
                "UserID {ActorID} enrolled StudentID {StudentID} in CourseID {CourseID} for {Semester}",
                CurrentUserID, dto.StudentID, dto.CourseID, dto.Semester);

            await _audit.LogAsync(CurrentUserID, AuditActions.EnrollmentCreated, "Enrollment", data!.EnrollID,
                $"StudentID {dto.StudentID} enrolled in CourseID {dto.CourseID} for {dto.Semester}");

            return CreatedAtAction(
                nameof(GetEnrollment),
                new { id = data!.EnrollID },
                new { message, data });
        }

        // =============================================
        //  POST: api/enrollment/bulk
        //  Registrar or Administrator — enroll many students into one course
        // =============================================
        [HttpPost("bulk")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> BulkEnroll([FromBody] BulkEnrollmentDTO dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var results = await _enrollmentService.BulkEnrollAsync(dto);

            var successCount = results.Count(r => r.Success);
            var failCount = results.Count(r => !r.Success);

            _logger.LogInformation(
                "Bulk enrollment by UserID {ActorID}: CourseID {CourseID} {Semester} — {SuccessCount} enrolled, {FailCount} skipped",
                CurrentUserID, dto.CourseID, dto.Semester, successCount, failCount);

            await _audit.LogAsync(CurrentUserID, AuditActions.EnrollmentBulk, "Enrollment", null,
                $"Bulk enrollment: CourseID {dto.CourseID}, {dto.Semester} — {successCount} enrolled, {failCount} skipped");

            return Ok(new
            {
                message = $"Bulk enrollment complete: {successCount} succeeded, {failCount} failed.",
                results
            });
        }

        // =============================================
        //  PUT: api/enrollment/{id}/drop
        //  Registrar, Administrator, or the owning Student
        // =============================================
        [HttpPut("{id:int}/drop")]
        public async Task<IActionResult> DropEnrollment(int id, [FromBody] DropEnrollmentDTO dto)
        {
            var enrollment = await _enrollmentService.GetEnrollmentByIdAsync(id);
            if (enrollment == null)
                throw new NotFoundException("ENROLLMENT_NOT_FOUND", "Enrollment", id);

            var isPrivileged = User.IsInRole("Registrar") || User.IsInRole("Administrator");

            if (!isPrivileged)
            {
                var own = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (own == null || own.StudentID != enrollment.StudentID)
                {
                    throw new ForbiddenException(
                        "CROSS_ENROLLMENT_DROP",
                        "You may only drop your own enrollments.");
                }
            }

            var (success, message) = await _enrollmentService.DropEnrollmentAsync(id, dto.Reason);

            if (!success)
                throw new ValidationException("DROP_INVALID", message);

            _logger.LogInformation(
                "UserID {ActorID} dropped EnrollID {EnrollID}", CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.EnrollmentDropped, "Enrollment", id,
                $"Enrollment dropped. Reason: {dto.Reason ?? "not specified"}");

            return Ok(new { message });
        }

        // =============================================
        //  PUT: api/enrollment/{id}/grade
        //  Internal — called by GradingService (M6) service-to-service.
        //  Auth is via X-API-Key header, not JWT.
        // =============================================
        [HttpPut("{id:int}/grade")]
        [AllowAnonymous]   // JWT not required — authenticated by X-API-Key below
        public async Task<IActionResult> SetGrade(int id, [FromBody] SetGradeDTO dto)
        {
            // Validate internal API key instead of JWT.
            // The expected key is read from InternalApi:Key in configuration
            // (override in production via env var InternalApi__Key).
            var expectedKey = _configuration["InternalApi:Key"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                _logger.LogError("InternalApi:Key is not configured — refusing internal grade-link call.");
                throw new UnauthorizedException(
                    "INTERNAL_API_KEY_NOT_CONFIGURED",
                    "Server is misconfigured. Contact an administrator.");
            }

            if (!Request.Headers.TryGetValue("X-API-Key", out var key) ||
                key != expectedKey)
            {
                throw new UnauthorizedException(
                    "INVALID_API_KEY",
                    "This endpoint requires a valid X-API-Key header.");
            }

            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var (success, message) = await _enrollmentService.SetGradeIdAsync(id, dto.GradeID);

            if (!success)
            {
                if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    throw new NotFoundException("ENROLLMENT_NOT_FOUND", "Enrollment", id);

                throw new ValidationException("GRADE_LINK_INVALID", message);
            }

            return Ok(new { message });
        }

        // ── Helper ──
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
