using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ReportingService.Models;
using ReportingService.Services.Interfaces;

namespace ReportingService.Controllers
{
    [ApiController]
    [Route("api/auditpackage")]                  // lowercase per project convention
    [Authorize(Roles = "Administrator,ComplianceOfficer")]
    public class AuditPackageController : ControllerBase
    {
        private readonly IAuditPackageService _auditPackageService;

        public AuditPackageController(IAuditPackageService auditPackageService)
        {
            _auditPackageService = auditPackageService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<AuditPackage>>> GetAllAuditPackages()
            => Ok(await _auditPackageService.GetAllAsync());

        [HttpGet("{id:int}")]
        public async Task<ActionResult<AuditPackage>> GetAuditPackage(int id)
        {
            var package = await _auditPackageService.GetByIdAsync(id);
            if (package == null)
            {
                throw new NotFoundException("AUDIT_PACKAGE_NOT_FOUND", "AuditPackage", id);
            }
            return Ok(package);
        }

        [HttpGet("range")]
        public async Task<ActionResult<IEnumerable<AuditPackage>>> GetByDateRange(
            [FromQuery] DateTime start,
            [FromQuery] DateTime end)
        {
            if (start > end)
            {
                throw new ValidationException(
                    "INVALID_DATE_RANGE",
                    "'start' must be on or before 'end'.");
            }

            return Ok(await _auditPackageService.GetByDateRangeAsync(start, end));
        }

        [HttpPost]
        public async Task<ActionResult<AuditPackage>> CreateAuditPackage([FromBody] AuditPackage package)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var created = await _auditPackageService.CreateAsync(package);
            return CreatedAtAction(nameof(GetAuditPackage), new { id = created.PackageID }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateAuditPackage(int id, [FromBody] AuditPackage package)
        {
            if (id != package.PackageID)
            {
                throw new ValidationException(
                    "ID_MISMATCH",
                    "The id in the URL does not match the package body.");
            }

            if (!await _auditPackageService.ExistsAsync(id))
            {
                throw new NotFoundException("AUDIT_PACKAGE_NOT_FOUND", "AuditPackage", id);
            }

            await _auditPackageService.UpdateAsync(package);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAuditPackage(int id)
        {
            if (!await _auditPackageService.ExistsAsync(id))
            {
                throw new NotFoundException("AUDIT_PACKAGE_NOT_FOUND", "AuditPackage", id);
            }

            await _auditPackageService.DeleteAsync(id);
            return NoContent();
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
