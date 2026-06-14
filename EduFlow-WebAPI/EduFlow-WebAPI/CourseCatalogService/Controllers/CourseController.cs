using CourseCatalogService.DTOs;
using CourseCatalogService.Services;
using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseCatalogService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CourseController : ControllerBase
    {
        private readonly ICourseService _service;
        private readonly AuditClient _audit;
        private readonly ILogger<CourseController> _logger;
        private readonly IConfiguration _configuration;

        public CourseController(
            ICourseService service,
            AuditClient audit,
            ILogger<CourseController> logger,
            IConfiguration configuration)
        {
            _service = service;
            _audit = audit;
            _logger = logger;
            _configuration = configuration;
        }

        private int CurrentUserID => User.GetUserId();

        // GET: api/Course
        // Any authenticated user
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CourseDTO>>> GetAll() =>
            Ok(await _service.GetAllAsync());

        // GET: api/Course/5
        // Any authenticated user
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CourseDTO>> GetById(int id)
        {
            var course = await _service.GetByIdAsync(id);
            return course == null
                ? NotFound(new { error = "COURSE_NOT_FOUND", message = $"Course with id {id} does not exist." })
                : Ok(course);
        }

        // =============================================
        //  GET: api/Course/internal/verify/{id}
        //  Internal — called service-to-service by StudentService to confirm
        //  a CourseID exists and is Active before creating an enrollment.
        //  Auth: X-API-Key header (no JWT — the calling service has none to forward).
        //  The expected key is read from InternalApi:Key in configuration
        //  (override in production via env var InternalApi__Key).
        // =============================================
        [HttpGet("internal/verify/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyCourseInternal(int id)
        {
            var expectedKey = _configuration["InternalApi:Key"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                _logger.LogError("InternalApi:Key is not configured — refusing internal verify call.");
                return StatusCode(500, new
                {
                    error = "INTERNAL_API_KEY_NOT_CONFIGURED",
                    message = "Server is misconfigured. Contact an administrator."
                });
            }

            if (!Request.Headers.TryGetValue("X-API-Key", out var key) ||
                key != expectedKey)
            {
                return Unauthorized(new
                {
                    error = "INVALID_API_KEY",
                    message = "This endpoint requires a valid X-API-Key header."
                });
            }

            var course = await _service.GetByIdAsync(id);

            if (course == null)
                return NotFound(new { exists = false, isActive = false });

            return Ok(new
            {
                exists = true,
                isActive = string.Equals(course.Status, "Active", StringComparison.OrdinalIgnoreCase),
                courseID = course.CourseID,
                code = course.Code,
                title = course.Title,
                status = course.Status,
                prerequisitesJSON = course.PrerequisitesJSON
            });
        }

        // POST: api/Course
        // Registrar and Administrator only
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator, DepartmentHead")]
        public async Task<ActionResult<CourseDTO>> Create([FromBody] CreateCourseDTO dto)
        {
            var created = await _service.CreateAsync(dto);
            _logger.LogInformation("UserID {ActorID} created CourseID {CourseID}", CurrentUserID, created.CourseID);
            await _audit.LogAsync(CurrentUserID, AuditActions.CourseCreated, "Course", created.CourseID,
                $"Course created: {created.Code} — {created.Title}");
            return CreatedAtAction(nameof(GetById), new { id = created.CourseID }, created);
        }

        // PUT: api/Course/5
        // Registrar and Administrator only
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<CourseDTO>> Update(int id, [FromBody] UpdateCourseDTO dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated == null)
                return NotFound(new { error = "COURSE_NOT_FOUND", message = $"Course with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} updated CourseID {CourseID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.CourseUpdated, "Course", id,
                $"Course updated: {updated.Code} — {updated.Title}, Status: {updated.Status}");
            return Ok(updated);
        }

        // DELETE: api/Course/5
        // Administrator only
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _service.DeleteAsync(id))
                return NotFound(new { error = "COURSE_NOT_FOUND", message = $"Course with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} deleted CourseID {CourseID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.CourseDeleted, "Course", id,
                $"Course deleted by UserID {CurrentUserID}");
            return NoContent();
        }
    }
}
