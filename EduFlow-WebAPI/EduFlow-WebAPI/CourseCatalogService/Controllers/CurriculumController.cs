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
    public class CurriculumController : ControllerBase
    {
        private readonly ICurriculumService _service;
        private readonly AuditClient _audit;
        private readonly ILogger<CurriculumController> _logger;

        public CurriculumController(
            ICurriculumService service,
            AuditClient audit,
            ILogger<CurriculumController> logger)
        {
            _service = service;
            _audit = audit;
            _logger = logger;
        }

        private int CurrentUserID => User.GetUserId();

        // GET: api/Curriculum
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CurriculumDTO>>> GetAll() =>
            Ok(await _service.GetAllAsync());

        // GET: api/Curriculum/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CurriculumDTO>> GetById(int id)
        {
            var curriculum = await _service.GetByIdAsync(id);
            return curriculum == null
                ? NotFound(new { error = "CURRICULUM_NOT_FOUND", message = $"Curriculum with id {id} does not exist." })
                : Ok(curriculum);
        }

        // POST: api/Curriculum
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<CurriculumDTO>> Create([FromBody] CreateCurriculumDTO dto)
        {
            var created = await _service.CreateAsync(dto);
            _logger.LogInformation("UserID {ActorID} created CurriculumID {CurriculumID}", CurrentUserID, created.CurriculumID);
            await _audit.LogAsync(CurrentUserID, AuditActions.CurriculumCreated, "Curriculum", created.CurriculumID,
                $"Curriculum created: {created.ProgramName}, Version {created.Version}, DeptID {created.DepartmentID}");
            return CreatedAtAction(nameof(GetById), new { id = created.CurriculumID }, created);
        }

        // PUT: api/Curriculum/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<CurriculumDTO>> Update(int id, [FromBody] UpdateCurriculumDTO dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated == null)
                return NotFound(new { error = "CURRICULUM_NOT_FOUND", message = $"Curriculum with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} updated CurriculumID {CurriculumID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.CurriculumUpdated, "Curriculum", id,
                $"Curriculum updated: {updated.ProgramName}, Version {updated.Version}, Status {updated.Status}");
            return Ok(updated);
        }

        // DELETE: api/Curriculum/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _service.DeleteAsync(id))
                return NotFound(new { error = "CURRICULUM_NOT_FOUND", message = $"Curriculum with id {id} does not exist." });
            _logger.LogInformation("UserID {ActorID} deleted CurriculumID {CurriculumID}", CurrentUserID, id);
            await _audit.LogAsync(CurrentUserID, AuditActions.CurriculumDeleted, "Curriculum", id,
                $"Curriculum deleted by UserID {CurrentUserID}");
            return NoContent();
        }
    }
}
