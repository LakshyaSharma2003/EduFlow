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
    [Route("api/transcripts")]
    [Authorize]
    public class TranscriptsController : ControllerBase
    {
        private readonly ITranscriptService _service;
        private readonly StudentClient _studentClient;
        private readonly AuditClient _audit;

        public TranscriptsController(
            ITranscriptService service,
            StudentClient studentClient,
            AuditClient audit)
        {
            _service = service;
            _studentClient = studentClient;
            _audit = audit;
        }

        // Privileged roles short-circuit the auth-by-self check.
        private bool CallerIsPrivileged() =>
            User.IsInRole("Registrar")
            || User.IsInRole("Administrator")
            || User.IsInRole("ComplianceOfficer")
            || User.IsInRole("Faculty")
            || User.IsInRole("DepartmentHead");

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
                    "You may only view your own transcript.");
            }
        }

        // =========================================================
        //  POST: api/transcripts
        //  Registrar / Admin issues a fresh transcript for a student.
        //  Creates a new version; supersedes any prior issued ones.
        // =========================================================
        [HttpPost]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> Issue([FromBody] IssueTranscriptDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            if (dto.StudentID <= 0)
            {
                throw new ValidationException(
                    "INVALID_STUDENT_ID",
                    "StudentID must be a positive integer.");
            }

            var issuedBy = User.GetUserId();
            var transcript = await _service.IssueTranscriptAsync(dto.StudentID, issuedBy);

            await _audit.LogAsync(issuedBy, AuditActions.TranscriptIssued, "Transcript", transcript.TranscriptID,
                $"Transcript issued for StudentID {dto.StudentID}, GPA {transcript.GPA}");

            return CreatedAtAction(nameof(GetById),
                new { id = transcript.TranscriptID },
                new { message = "Transcript issued successfully.", transcript });
        }

        // =========================================================
        //  GET: api/transcripts/{id}
        //  Privileged roles see any transcript. A Student may view ONLY their
        //  own — the transcript row stores StudentID directly, so we compare
        //  it against the caller's resolved StudentID.
        // =========================================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var transcript = await _service.GetByIdAsync(id);
            if (transcript == null)
                throw new NotFoundException("TRANSCRIPT_NOT_FOUND", "Transcript", id);

            await EnsureCallerOwnsStudentAsync(transcript.StudentID);

            return Ok(transcript);
        }

        // =========================================================
        //  GET: api/transcripts/student/{studentId}/latest
        //  Return the most recent (active) transcript version.
        //  Privileged roles see any. A Student may view ONLY their own.
        // =========================================================
        [HttpGet("student/{studentId:int}/latest")]
        public async Task<IActionResult> GetLatestForStudent(int studentId)
        {
            await EnsureCallerOwnsStudentAsync(studentId);

            var t = await _service.GetLatestForStudentAsync(studentId);
            if (t == null)
                throw new NotFoundException(
                    "TRANSCRIPT_NOT_FOUND",
                    "Transcript not found",
                    $"No transcript has been issued for student {studentId}.");

            return Ok(t);
        }

        // =========================================================
        //  GET: api/transcripts/student/{studentId}/history
        //  Return all versions in descending order — full audit trail.
        // =========================================================
        [HttpGet("student/{studentId:int}/history")]
        [Authorize(Roles = "Registrar,Administrator,ComplianceOfficer,Faculty,DepartmentHead")]
        public async Task<IActionResult> GetHistory(int studentId)
        {
            var versions = await _service.GetAllVersionsForStudentAsync(studentId);
            return Ok(versions);
        }

        // =========================================================
        //  POST: api/transcripts/{id}/revoke
        //  Mark a transcript as revoked (does NOT delete — audit trail).
        // =========================================================
        [HttpPost("{id:int}/revoke")]
        [Authorize(Roles = "Registrar,Administrator")]
        public async Task<IActionResult> Revoke(int id)
        {
            var revokedBy = User.GetUserId();
            var t = await _service.RevokeAsync(id, revokedBy);

            _ = _audit.LogAsync(revokedBy, AuditActions.TranscriptRevoked, "Transcript", id,
                $"Transcript {id} revoked for StudentID {t.StudentID} by UserID {revokedBy}");

            return Ok(new
            {
                message = "Transcript revoked successfully.",
                transcriptId = t.TranscriptID,
                status = t.Status
            });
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
