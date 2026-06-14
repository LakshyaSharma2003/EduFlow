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
    public class TimetableController : ControllerBase
    {
        private readonly ITimetableService _service;
        private readonly AuditClient _audit;
        private readonly ILogger<TimetableController> _logger;

        public TimetableController(
            ITimetableService service,
            AuditClient audit,
            ILogger<TimetableController> logger)
        {
            _service = service;
            _audit = audit;
            _logger = logger;
        }

        private int CurrentUserID => User.GetUserId();

        // ── Read operations (any authenticated user) ──────────────────

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TimetableDTO>>> GetAll() =>
            Ok(await _service.GetAllAsync());

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TimetableDTO>> GetById(int id)
        {
            var timetable = await _service.GetByIdAsync(id);
            if (timetable == null)
                throw new NotFoundException("TIMETABLE_NOT_FOUND", "Timetable", id);
            return Ok(timetable);
        }

        [HttpGet("by-semester/{semester}")]
        public async Task<ActionResult<IEnumerable<TimetableDTO>>> GetBySemester(string semester) =>
            Ok(await _service.GetBySemesterAsync(semester));

        [HttpGet("by-course/{courseId:int}")]
        public async Task<ActionResult<IEnumerable<TimetableDTO>>> GetByCourse(
            int courseId, [FromQuery] string? semester = null) =>
            Ok(await _service.GetByCourseAsync(courseId, semester));

        [HttpGet("by-faculty/{facultyId:int}")]
        public async Task<ActionResult<IEnumerable<TimetableDTO>>> GetByFaculty(
            int facultyId, [FromQuery] string? semester = null) =>
            Ok(await _service.GetByFacultyAsync(facultyId, semester));

        [HttpGet("by-room/{roomId:int}")]
        public async Task<ActionResult<IEnumerable<TimetableDTO>>> GetByRoom(
            int roomId, [FromQuery] string? semester = null) =>
            Ok(await _service.GetByRoomAsync(roomId, semester));

        // ── Write operations (Registrar / Administrator only) ─────────

        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator,DepartmentHead")]
        public async Task<ActionResult<TimetableDTO>> Create(CreateTimetableDTO dto)
        {
            var created = await _service.CreateAsync(dto);
            _logger.LogInformation(
                "UserID {ActorID} created TimetableID {TimetableID} for CourseID {CourseID}",
                CurrentUserID, created.TimetableID, created.CourseID);

            await _audit.LogAsync(CurrentUserID, AuditActions.TimetableCreated, "Timetable", created.TimetableID,
                $"Timetable created: CourseID {created.CourseID}, FacultyID {created.FacultyID}, " +
                $"Room {created.RoomID}, {created.DayOfWeek} {created.StartTime}-{created.EndTime}, Semester {created.Semester}");

            return CreatedAtAction(nameof(GetById), new { id = created.TimetableID }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator,DepartmentHead")]
        public async Task<ActionResult<TimetableDTO>> Update(int id, UpdateTimetableDTO dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated == null)
                throw new NotFoundException("TIMETABLE_NOT_FOUND", "Timetable", id);

            _logger.LogInformation(
                "UserID {ActorID} updated TimetableID {TimetableID}",
                CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.TimetableUpdated, "Timetable", id,
                $"Timetable updated: CourseID {updated.CourseID}, FacultyID {updated.FacultyID}, " +
                $"Room {updated.RoomID}, {updated.DayOfWeek} {updated.StartTime}-{updated.EndTime}, Status {updated.Status}");

            return Ok(updated);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Registrar,Administrator,DepartmentHead")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _service.DeleteAsync(id))
                throw new NotFoundException("TIMETABLE_NOT_FOUND", "Timetable", id);

            _logger.LogInformation(
                "UserID {ActorID} deleted TimetableID {TimetableID}",
                CurrentUserID, id);

            await _audit.LogAsync(CurrentUserID, AuditActions.TimetableDeleted, "Timetable", id,
                $"Timetable {id} deleted by UserID {CurrentUserID}");

            return NoContent();
        }

        // ── Conflict pre-flight check (any authenticated user) ────────
        // Read-only — useful for the registrar UI to surface conflicts before submitting.
        [HttpPost("check-conflicts")]
        public async Task<ActionResult<IEnumerable<TimetableConflictDTO>>> CheckConflicts(
            CreateTimetableDTO dto) =>
            Ok(await _service.CheckConflictsAsync(dto));

        // ── Semester publishing (Registrar / Administrator only) ──────
        [HttpPost("publish/{semester}")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<object>> Publish(string semester)
        {
            var count = await _service.PublishSemesterAsync(semester);
            _logger.LogInformation(
                "UserID {ActorID} published {Count} timetable rows for semester {Semester}",
                CurrentUserID, count, semester);

            await _audit.LogAsync(CurrentUserID, AuditActions.TimetableUpdated, "Timetable", null,
                $"Timetable published for semester {semester}: {count} entries set to Published");

            return Ok(new { semester, publishedCount = count });
        }

        [HttpPost("generate")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<ActionResult<GenerateTimetableResponseDTO>> Generate(
            GenerateTimetableRequestDTO request)
        {
            var result = await _service.GenerateAsync(request);
            _logger.LogInformation(
                "UserID {ActorID} ran auto-generation for semester {Semester}: " +
                "{Scheduled} scheduled, {Unscheduled} unscheduled",
                CurrentUserID, request.Semester, result.Scheduled.Count, result.Unscheduled.Count);

            await _audit.LogAsync(CurrentUserID, AuditActions.TimetableCreated, "Timetable", null,
                $"Auto-generation for semester {request.Semester}: {result.Scheduled.Count} scheduled, {result.Unscheduled.Count} unscheduled");

            return Ok(result);
        }
    }
}
