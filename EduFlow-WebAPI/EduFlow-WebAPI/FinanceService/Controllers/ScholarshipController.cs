using FinanceService.Clients;
using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using FinanceService.DTOs;
using FinanceService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FinanceService.Controllers
{
    [ApiController]
    [Route("api/scholarship")]
    [Authorize]
    public class ScholarshipController : ControllerBase
    {
        private readonly IScholarshipService _service;
        private readonly AuditClient _audit;
        private readonly StudentClient _studentClient;

        public ScholarshipController(IScholarshipService service, AuditClient audit, StudentClient studentClient)
        {
            _service = service;
            _audit = audit;
            _studentClient = studentClient;
        }

        private int CurrentUserID => User.GetUserId();

        // =============================================
        //  POST: api/scholarship
        // =============================================
        [HttpPost]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Create([FromBody] CreateScholarshipDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var awardedBy = User.GetUserId();
            var scholarship = await _service.CreateAsync(dto, awardedBy);

            await _audit.LogAsync(awardedBy, AuditActions.ScholarshipCreated, "Scholarship", scholarship.ScholarshipID,
                $"Scholarship awarded: StudentID {scholarship.StudentID}, Program '{scholarship.ProgramName}', Amount {scholarship.Amount}");

            return CreatedAtAction(
                nameof(GetById),
                new { id = scholarship.ScholarshipID },
                scholarship);
        }

        // =============================================
        //  GET: api/scholarship/{id}
        // =============================================


        [HttpGet]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetAll()
    => Ok(await _service.GetAllAsync());

        [HttpGet("{id:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetById(int id)
        {
            var scholarship = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("SCHOLARSHIP_NOT_FOUND", "Scholarship", id);

            return Ok(scholarship);
        }

        // =============================================
        //  GET: api/scholarship/student/{studentId}
        // =============================================
        [HttpGet("student/{studentId:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,Registrar,Student")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            // Student may only view their own data
            if (User.IsInRole("Student"))
            {
                var own = await _studentClient.GetMyStudentIdAsync();
                if (own == null || own.Value != studentId)
                    throw new ForbiddenException("ACCESS_DENIED", "You may only view your own scholarship data.");
            }
            return Ok(await _service.GetByStudentAsync(studentId));
        }

        // =============================================
        //  PATCH: api/scholarship/{id}
        // =============================================
        [HttpPatch("{id:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateScholarshipDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var updated = await _service.UpdateAsync(id, dto);

            await _audit.LogAsync(CurrentUserID, AuditActions.ScholarshipUpdated, "Scholarship", id,
                $"Scholarship {id} updated. New status: {updated.Status}, Amount: {updated.Amount}");

            return Ok(updated);
        }

        // =============================================
        //  DELETE: api/scholarship/{id}
        //  Soft-delete.
        // =============================================
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);

            await _audit.LogAsync(CurrentUserID, AuditActions.ScholarshipDeleted, "Scholarship", id,
                $"Scholarship {id} deleted (soft-delete) by UserID {CurrentUserID}");

            return NoContent();
        }

        // ----- helpers -----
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
