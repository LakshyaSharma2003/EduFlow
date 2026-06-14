using GradingService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GradingService.Controllers
{
    /// <summary>
    /// Aggregated read endpoints consumed primarily by M8 ReportingService for
    /// the academic dashboard. Mirrors the shape of M3's /api/attendance/summary.
    /// </summary>
    [ApiController]
    [Route("api/grading")]
    [Authorize]
    public class GradingSummaryController : ControllerBase
    {
        private readonly IGradingService _service;

        public GradingSummaryController(IGradingService service)
        {
            _service = service;
        }

        // =========================================================
        //  GET: api/grading/summary
        //  Returns one row per (Semester, GradeLetter) with count + avg marks.
        //  Restricted to privileged roles — this is system-wide data.
        // =========================================================
        [HttpGet("summary")]
        [Authorize(Roles = "Administrator,Registrar,ComplianceOfficer,DepartmentHead,Faculty")]
        public IActionResult GetSummary()
            => Ok(_service.GetGradeSummary());
    }
}
