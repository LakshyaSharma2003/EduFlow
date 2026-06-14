using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ReportingService.Models;
using ReportingService.Services.Interfaces;

namespace ReportingService.Controllers
{
    [ApiController]
    [Route("api/kpi")]                          // lowercase per project convention
    [Authorize]
    public class KPIController : ControllerBase
    {
        private readonly IKPIService _kpiService;

        public KPIController(IKPIService kpiService)
        {
            _kpiService = kpiService;
        }

        [HttpGet]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<IEnumerable<KPI>>> GetAllKPIs()
            => Ok(await _kpiService.GetAllAsync());

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<KPI>> GetKPI(int id)
        {
            var kpi = await _kpiService.GetByIdAsync(id);
            if (kpi == null)
            {
                throw new NotFoundException("KPI_NOT_FOUND", "KPI", id);
            }
            return Ok(kpi);
        }

        [HttpGet("period/{period}")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead")]
        public async Task<ActionResult<IEnumerable<KPI>>> GetKPIsByPeriod(string period)
            => Ok(await _kpiService.GetByPeriodAsync(period));

        [HttpPost]
        [Authorize(Roles = "Administrator,ComplianceOfficer")]
        public async Task<ActionResult<KPI>> CreateKPI([FromBody] KPI kpi)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var created = await _kpiService.CreateAsync(kpi);
            return CreatedAtAction(nameof(GetKPI), new { id = created.KPIID }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Administrator,ComplianceOfficer")]
        public async Task<IActionResult> UpdateKPI(int id, [FromBody] KPI kpi)
        {
            if (id != kpi.KPIID)
            {
                throw new ValidationException(
                    "ID_MISMATCH",
                    "The id in the URL does not match the KPI body.");
            }

            if (!await _kpiService.ExistsAsync(id))
            {
                throw new NotFoundException("KPI_NOT_FOUND", "KPI", id);
            }

            await _kpiService.UpdateAsync(kpi);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator,ComplianceOfficer")]
        public async Task<IActionResult> DeleteKPI(int id)
        {
            if (!await _kpiService.ExistsAsync(id))
            {
                throw new NotFoundException("KPI_NOT_FOUND", "KPI", id);
            }

            await _kpiService.DeleteAsync(id);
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
