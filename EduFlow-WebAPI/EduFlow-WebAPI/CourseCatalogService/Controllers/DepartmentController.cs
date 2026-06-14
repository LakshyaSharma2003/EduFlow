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
    public class DepartmentController : ControllerBase
    {
        private readonly IDepartmentService _service;
        private readonly AuditClient _audit;
        private readonly ILogger<DepartmentController> _logger;
        private readonly IConfiguration _configuration;

        public DepartmentController(
            IDepartmentService service,
            AuditClient audit,
            ILogger<DepartmentController> logger,
            IConfiguration configuration)
        {
            _service = service;
            _audit = audit;
            _logger = logger;
            _configuration = configuration;
        }

        private int CurrentUserID => User.GetUserId();

        // GET: api/Department
        // Any authenticated user
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DepartmentDTO>>> GetAll() =>
            Ok(await _service.GetAllAsync());

        // GET: api/Department/5
        // Any authenticated user
        [HttpGet("{id:int}")]
        public async Task<ActionResult<DepartmentDTO>> GetById(int id)
        {
            var dept = await _service.GetByIdAsync(id);
            return dept == null
                ? NotFound(new { error = "DEPARTMENT_NOT_FOUND", message = $"Department with id {id} does not exist." })
                : Ok(dept);
        }

        // =============================================
        //  GET: api/Department/internal/verify/{id}
        //  Internal — called service-to-service by StudentService to confirm
        //  a DepartmentID exists and is Active before creating a student profile.
        //  Auth: X-API-Key header (no JWT — the calling service has none to forward).
        //  The expected key is read from InternalApi:Key in configuration
        //  (override in production via env var InternalApi__Key).
        // =============================================
        [HttpGet("internal/verify/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyDepartmentInternal(int id)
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

            var dept = await _service.GetByIdAsync(id);

            if (dept == null)
                return NotFound(new { exists = false, isActive = false });

            return Ok(new
            {
                exists = true,
                isActive = string.Equals(dept.Status, "Active", StringComparison.OrdinalIgnoreCase),
                deptID = dept.DeptID,
                name = dept.Name,
                status = dept.Status
            });
        }

        // POST: api/Department
        // Registrar and Administrator only
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<DepartmentDTO>> Create([FromBody] CreateDepartmentDTO dto)
        {
            var created = await _service.CreateAsync(dto);
            _logger.LogInformation("UserID {ActorID} created DepartmentID {DeptID}", CurrentUserID, created.DeptID);
            await _audit.LogAsync(CurrentUserID, AuditActions.DepartmentCreated, "Department", created.DeptID,
                $"Department created: {created.Name}");
            return CreatedAtAction(nameof(GetById), new { id = created.DeptID }, created);
        }

        // PUT: api/Department/5
        // Registrar and Administrator only
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<DepartmentDTO>> Update(int id, [FromBody] UpdateDepartmentDTO dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated == null)
                return NotFound(new { error = "DEPARTMENT_NOT_FOUND", message = $"Department with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} updated DepartmentID {DeptID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.DepartmentUpdated, "Department", id,
                $"Department updated: {updated.Name}, Status {updated.Status}");
            return Ok(updated);
        }

        // DELETE: api/Department/5
        // Administrator only
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _service.DeleteAsync(id))
                return NotFound(new { error = "DEPARTMENT_NOT_FOUND", message = $"Department with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} deleted DepartmentID {DeptID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.DepartmentDeleted, "Department", id,
                $"Department deleted by UserID {CurrentUserID}");
            return NoContent();
        }
    }
}
