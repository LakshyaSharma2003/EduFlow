using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using GradingService.DTOs;
using GradingService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GradingService.Controllers
{
    [ApiController]
    [Route("api/grade-changes")]
    [Authorize]
    public class GradeChangeController : ControllerBase
    {
        private readonly IGradingService _service;
        private readonly AuditClient _audit;

        public GradeChangeController(IGradingService service, AuditClient audit)
        {
            _service = service;
            _audit = audit;
        }

        [HttpPost]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Submit([FromBody] CreateGradeChangeRequestDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var requestedBy = User.GetUserId();
            var request = await _service.SubmitChangeRequestAsync(dto, requestedBy);

            _ = _audit.LogAsync(requestedBy, AuditActions.GradeChangeRequested, "GradeChangeRequest", request.RequestID,
                $"Grade change requested for GradeID {dto.GradeID}. Reason: {dto.Reason}");

            return CreatedAtAction(nameof(GetForGrade),
                new { gradeId = request.GradeID },
                new { message = "Grade change request submitted.", request });
        }

        [HttpPost("{id:int}/decide")]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public async Task<IActionResult> Decide(int id, [FromBody] GradeChangeDecisionDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var decidedBy = User.GetUserId();
            var request = await _service.DecideChangeRequestAsync(id, dto, decidedBy);

            _ = _audit.LogAsync(decidedBy, AuditActions.GradeChangeDecided, "GradeChangeRequest", id,
                $"Grade change request {dto.Decision} by UserID {decidedBy}. GradeID {request.GradeID}. Comment: {dto.Comment}");

            return Ok(new { message = $"Grade change request {dto.Decision.ToLower()}.", request });
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public IActionResult GetPending() => Ok(_service.GetPendingChangeRequests());

        [HttpGet("grade/{gradeId:int}")]
        [Authorize(Roles = "Faculty,Registrar,DepartmentHead,Administrator,ComplianceOfficer")]
        public IActionResult GetForGrade(int gradeId) => Ok(_service.GetChangeRequestsForGrade(gradeId));

        [HttpGet]
        [Authorize(Roles = "Registrar,DepartmentHead,Administrator")]
        public IActionResult GetAll()
        {
            return Ok(_service.GetAllChangeRequests());
        }

        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
            => modelState.Where(kvp => kvp.Value!.Errors.Count > 0)
                         .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
    }
}
