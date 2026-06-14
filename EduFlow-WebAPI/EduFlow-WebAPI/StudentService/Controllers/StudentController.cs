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
    [Route("api/student")]
    [Authorize]
    public class StudentController : ControllerBase
    {
        private readonly IStudentService _studentService;
        private readonly AuditClient _audit;
        private readonly ILogger<StudentController> _logger;

        public StudentController(
            IStudentService studentService,
            AuditClient audit,
            ILogger<StudentController> logger)
        {
            _studentService = studentService;
            _audit = audit;
            _logger = logger;
        }

        private int CurrentUserID => User.GetUserId();

        // =============================================
        //  GET: api/student
        //  Registrar, DepartmentHead, Administrator
        // =============================================
        [HttpGet]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator,FinanceOfficer")]
        public async Task<IActionResult> GetAllStudents()
        {
            var students = await _studentService.GetAllStudentsAsync();
            return Ok(students);
        }

        // =============================================
        //  GET: api/student/{id}
        //  Student can view their own. Registrar, DepartmentHead, Administrator can view anyone.
        // =============================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetStudent(int id)
        {

            var isPrivileged = User.IsInRole("Faculty") ||
                               User.IsInRole("Registrar") ||
                               User.IsInRole("DepartmentHead") ||
                               User.IsInRole("Administrator") ||
                               User.IsInRole("FinanceOfficer");

            if (!isPrivileged)
            {
                // Student can only view their own profile — resolve via UserID from JWT
                var own = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (own == null || own.StudentID != id)
                {
                    throw new ForbiddenException(
                        "CROSS_STUDENT_ACCESS",
                        "You may only view your own student profile.");
                }
            }

            var student = await _studentService.GetStudentByIdAsync(id);
            if (student == null)
                throw new NotFoundException("STUDENT_NOT_FOUND", "Student", id);

            return Ok(student);
        }

        // =============================================
        //  GET: api/student/me
        //  Convenience endpoint — returns the calling student's own profile
        //  without needing to know their StudentID.
        // =============================================
        [HttpGet("me")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyProfile()
        {
            var student = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
            if (student == null)
                throw new NotFoundException(
                    "STUDENT_PROFILE_NOT_FOUND",
                    "Student profile not found",
                    "No student profile is linked to your account. Contact the registrar.");

            return Ok(student);
        }

        // =============================================
        //  GET: api/student/roll/{rollNumber}
        //  Registrar, DepartmentHead, Administrator
        // =============================================
        [HttpGet("roll/{rollNumber}")]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public async Task<IActionResult> GetByRollNumber(string rollNumber)
        {
            var student = await _studentService.GetStudentByRollNumberAsync(rollNumber);
            if (student == null)
                throw new NotFoundException(
                    "STUDENT_NOT_FOUND",
                    "Student not found",
                    $"No student found with roll number '{rollNumber}'.");

            return Ok(student);
        }

        // =============================================
        //  GET: api/student/department/{departmentId}
        //  Registrar, DepartmentHead, Administrator
        // =============================================
        [HttpGet("department/{departmentId:int}")]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public async Task<IActionResult> GetByDepartment(int departmentId)
        {
            var students = await _studentService.GetStudentsByDepartmentAsync(departmentId);
            return Ok(students);
        }

        // =============================================
        //  POST: api/student
        //  Registrar or Administrator — creates a new student profile.
        //  A User with Role="Student" must already exist in IdentityService (M1).
        // =============================================
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> CreateStudent([FromBody] CreateStudentDTO dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var (success, message, data) = await _studentService.CreateStudentAsync(dto);

            if (!success)
            {
                if (message.Contains("already exists", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("already assigned", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException("STUDENT_CONFLICT", message);
                }

                throw new ValidationException("STUDENT_CREATE_INVALID", message);
            }

            _logger.LogInformation(
                "UserID {ActorID} created student profile StudentID {StudentID}",
                CurrentUserID, data!.StudentID);

            await _audit.LogAsync(CurrentUserID, AuditActions.StudentCreated, "Student", data.StudentID,
                $"Student profile created for UserID {dto.UserID}, RollNumber {dto.RollNumber}, DeptID {dto.DepartmentID}");

            return CreatedAtAction(
                nameof(GetStudent),
                new { id = data.StudentID },
                new { message, data });
        }

        // =============================================
        //  PUT: api/student/{id}
        //  Registrar and Administrator can update anyone.
        //  Students can update their own contact/address only (Status change blocked).
        // =============================================
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateStudent(int id, [FromBody] UpdateStudentDTO dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var isPrivileged = User.IsInRole("Registrar") || User.IsInRole("Administrator");

            if (!isPrivileged)
            {
                var own = await _studentService.GetStudentByUserIdAsync(CurrentUserID);
                if (own == null || own.StudentID != id)
                {
                    throw new ForbiddenException(
                        "CROSS_STUDENT_ACCESS",
                        "You may only update your own student profile.");
                }

                // Students cannot change their own Status — registrar-only operation
                var current = await _studentService.GetStudentByIdAsync(id);
                if (current != null && dto.Status != current.Status)
                {
                    throw new ForbiddenException(
                        "STATUS_CHANGE_FORBIDDEN",
                        "Students cannot change their own enrollment status.");
                }
            }

            var (success, message) = await _studentService.UpdateStudentAsync(id, dto);

            if (!success)
                throw new NotFoundException("STUDENT_NOT_FOUND", "Student", id);

            _logger.LogInformation(
                "UserID {ActorID} updated student profile StudentID {StudentID}",
                CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.StudentUpdated, "Student", id,
                $"Student profile updated. Status set to: {dto.Status}");

            return Ok(new { message });
        }

        // =============================================
        //  PUT: api/student/{id}/suspend
        //  Registrar and Administrator only
        // =============================================
        [HttpPut("{id:int}/suspend")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> SuspendStudent(int id)
        {
            var (success, message) = await _studentService.SuspendStudentAsync(id);

            if (!success)
            {
                if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    throw new NotFoundException("STUDENT_NOT_FOUND", "Student", id);

                throw new ValidationException("SUSPEND_INVALID", message);
            }

            _logger.LogInformation(
                "UserID {ActorID} suspended StudentID {StudentID}", CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.StudentSuspended, "Student", id,
                $"Student suspended by UserID {CurrentUserID}");

            return Ok(new { message });
        }

        // =============================================
        //  PUT: api/student/{id}/graduate
        //  Registrar and Administrator only
        // =============================================
        [HttpPut("{id:int}/graduate")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> GraduateStudent(int id)
        {
            var (success, message) = await _studentService.GraduateStudentAsync(id);

            if (!success)
            {
                if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    throw new NotFoundException("STUDENT_NOT_FOUND", "Student", id);

                throw new ValidationException("GRADUATE_INVALID", message);
            }

            _logger.LogInformation(
                "UserID {ActorID} marked StudentID {StudentID} as Graduated", CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.StudentGraduated, "Student", id,
                $"Student marked as Graduated by UserID {CurrentUserID}");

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
