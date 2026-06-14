using EduFlow.Shared.Errors;
using FinanceService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceService.Controllers
{
    /// <summary>
    /// Aggregated finance data for institutional dashboards.
    /// M8 ReportingService calls /api/finance/summary to populate the finance dashboard.
    /// Mirrors the pattern of M3's /api/attendance/summary and M6's /api/grading/summary.
    /// </summary>
    [ApiController]
    [Route("api/finance")]
    [Authorize]
    public class FinanceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;

        public FinanceController(IInvoiceService invoiceService)
        {
            _invoiceService = invoiceService;
        }

        // =============================================
        //  GET: api/finance/summary
        //  Aggregated buckets, no PII, suitable for dashboards.
        //  Optional ?from=...&to=... date filters.
        //
        //  Required endpoint — M8 ReportingService consumes this.
        // =============================================
        [HttpGet("summary")]
        [Authorize(Roles = "Administrator,FinanceOfficer,ComplianceOfficer,Registrar")]
        public async Task<IActionResult> GetSummary(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to   = null)
        {
            if (from.HasValue && to.HasValue && from.Value > to.Value)
            {
                throw new ValidationException(
                    "INVALID_DATE_RANGE",
                    "'from' date must be on or before 'to' date.");
            }

            var summary = await _invoiceService.GetSummaryAsync(from, to);
            return Ok(summary);
        }
    }
}
