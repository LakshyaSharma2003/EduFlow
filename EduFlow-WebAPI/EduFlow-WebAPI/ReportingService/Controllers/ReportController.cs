using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ReportingService.Models;
using ReportingService.Services.Interfaces;

namespace ReportingService.Controllers
{
    [ApiController]
    [Route("api/report")]                        // lowercase per project convention
    [Authorize]                                  // every endpoint requires JWT
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        // =============================================
        //  CRUD ENDPOINTS
        // =============================================

        [HttpGet]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<IEnumerable<Report>>> GetAllReports()
        {
            var reports = await _reportService.GetAllAsync();
            return Ok(reports);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<Report>> GetReport(int id)
        {
            var report = await _reportService.GetByIdAsync(id);
            if (report == null)
            {
                throw new NotFoundException("REPORT_NOT_FOUND", "Report", id);
            }
            return Ok(report);
        }

        [HttpGet("scope/{scope}")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<IEnumerable<Report>>> GetReportsByScope(string scope)
        {
            var reports = await _reportService.GetByScopeAsync(scope);
            return Ok(reports);
        }

        [HttpPost]
        [Authorize(Roles = "Administrator,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<Report>> CreateReport([FromBody] Report report)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            // Set GeneratedBy from JWT — never trust the request body
            var sid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            report.GeneratedBy = int.TryParse(sid, out var uid) ? uid : 0;

            // Set generation time server-side
            report.GeneratedAt = DateTime.UtcNow;

            // Build a ReportURI from scope + timestamp
            report.ReportURI = $"/reports/{report.Scope?.ToLower()}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";

            var created = await _reportService.CreateAsync(report);
            return CreatedAtAction(nameof(GetReport), new { id = created.ReportID }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Administrator,ComplianceOfficer")]
        public async Task<IActionResult> UpdateReport(int id, [FromBody] Report report)
        {
            if (id != report.ReportID)
            {
                throw new ValidationException(
                    "ID_MISMATCH",
                    "The id in the URL does not match the report body.");
            }

            if (!await _reportService.ExistsAsync(id))
            {
                throw new NotFoundException("REPORT_NOT_FOUND", "Report", id);
            }

            await _reportService.UpdateAsync(report);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator,ComplianceOfficer")]
        public async Task<IActionResult> DeleteReport(int id)
        {
            if (!await _reportService.ExistsAsync(id))
            {
                throw new NotFoundException("REPORT_NOT_FOUND", "Report", id);
            }

            await _reportService.DeleteAsync(id);
            return NoContent();
        }

        // =============================================
        //  DASHBOARDS — aggregated data from sibling services.
        //  No try/catch needed — ExceptionMiddleware maps HttpRequestException
        //  to 503 UPSTREAM_UNAVAILABLE automatically. Service layer also
        //  catches per-call so partial outages return zeros, not failures.
        // =============================================

        [HttpGet("dashboard/enrollment")]
        [Authorize(Roles = "Administrator,Registrar,DepartmentHead,ComplianceOfficer,Auditor")]
        public async Task<ActionResult<object>> GetEnrollmentDashboard()
            => Ok(await _reportService.GetEnrollmentDashboardAsync());

        [HttpGet("dashboard/academic")]
        [Authorize(Roles = "Administrator,Registrar,DepartmentHead,Faculty,ComplianceOfficer,Auditor")]
        public async Task<ActionResult<object>> GetAcademicDashboard()
            => Ok(await _reportService.GetAcademicDashboardAsync());

        [HttpGet("dashboard/finance")]
        [Authorize(Roles = "Administrator,FinanceOfficer,ComplianceOfficer,Auditor")]
        public async Task<ActionResult<object>> GetFinanceDashboard()
            => Ok(await _reportService.GetFinanceDashboardAsync());

        // =============================================
        //  Helper
        // =============================================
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
