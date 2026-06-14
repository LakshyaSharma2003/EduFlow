using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimetableSchedulingService.DTOs;
using TimetableSchedulingService.Services;

namespace TimetableSchedulingService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RoomController : ControllerBase
    {
        private readonly IRoomService _service;
        private readonly AuditClient _audit;
        private readonly ILogger<RoomController> _logger;

        public RoomController(
            IRoomService service,
            AuditClient audit,
            ILogger<RoomController> logger)
        {
            _service = service;
            _audit = audit;
            _logger = logger;
        }

        private int CurrentUserID => User.GetUserId();

        // ── Read operations (any authenticated user) ──────────────────

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RoomDTO>>> GetAll() =>
            Ok(await _service.GetAllAsync());

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RoomDTO>> GetById(int id)
        {
            var room = await _service.GetByIdAsync(id);
            if (room == null)
                throw new NotFoundException("ROOM_NOT_FOUND", "Room", id);
            return Ok(room);
        }

        [HttpGet("by-building/{building}")]
        public async Task<ActionResult<IEnumerable<RoomDTO>>> GetByBuilding(string building) =>
            Ok(await _service.GetByBuildingAsync(building));

        // ── Write operations (Registrar / Administrator only) ─────────

        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<RoomDTO>> Create(CreateRoomDTO dto)
        {
            var created = await _service.CreateAsync(dto);
            _logger.LogInformation(
                "UserID {ActorID} created RoomID {RoomID} ({Building}/{Name})",
                CurrentUserID, created.RoomID, created.Building, created.Name);

            await _audit.LogAsync(CurrentUserID, AuditActions.RoomCreated, "Room", created.RoomID,
                $"Room created: {created.Building}/{created.Name}, Capacity {created.Capacity}");

            return CreatedAtAction(nameof(GetById), new { id = created.RoomID }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<RoomDTO>> Update(int id, UpdateRoomDTO dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated == null)
                throw new NotFoundException("ROOM_NOT_FOUND", "Room", id);

            _logger.LogInformation(
                "UserID {ActorID} updated RoomID {RoomID}",
                CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.RoomUpdated, "Room", id,
                $"Room updated: {updated.Building}/{updated.Name}, Capacity {updated.Capacity}, Status {updated.Status}");

            return Ok(updated);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _service.DeleteAsync(id))
                throw new NotFoundException("ROOM_NOT_FOUND", "Room", id);

            _logger.LogInformation(
                "UserID {ActorID} deleted RoomID {RoomID}",
                CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.RoomDeleted, "Room", id,
                $"Room {id} deleted by UserID {CurrentUserID}");

            return NoContent();
        }
    }
}
