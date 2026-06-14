using AttendanceTracking.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceTracking.Controllers
{
    // =========================================================================
    //  InternalAttendanceController
    //  -------------------------------------------------------------------------
    //  Service-to-service endpoints called by NotificationService's background
    //  worker. NO user JWT is involved - protected by X-API-Key only.
    //
    //  Read-only; this controller never mutates state.
    // =========================================================================
    [ApiController]
    [Route("api/attendance/internal")]
    [AllowAnonymous]
    public class InternalAttendanceController : ControllerBase
    {
        private readonly AttendanceDbContext _db;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InternalAttendanceController> _logger;

        public InternalAttendanceController(
            AttendanceDbContext db,
            IConfiguration configuration,
            ILogger<InternalAttendanceController> logger)
        {
            _db = db;
            _configuration = configuration;
            _logger = logger;
        }

        // =====================================================================
        //  GET: api/attendance/internal/at-risk?threshold=75
        //
        //  Returns (StudentID, CourseID, AttendancePercent) tuples for every
        //  enrollment whose attendance % is below the given threshold.
        //  Excused absences are EXCLUDED from the denominator
        //  (matches the B-011 fix on the student-facing UI).
        //
        //  Auth: X-API-Key header.
        // =====================================================================
        [HttpGet("at-risk")]
        public async Task<IActionResult> GetAtRiskStudents([FromQuery] int threshold = 75)
        {
            var keyCheck = ValidateApiKey();
            if (keyCheck != null) return keyCheck;

            if (threshold < 1 || threshold > 100) threshold = 75;

            var rows = await _db.Attendances
                .GroupBy(a => new { a.StudentID, a.CourseID })
                .Select(g => new
                {
                    StudentID = g.Key.StudentID,
                    CourseID = g.Key.CourseID,
                    Total = g.Count(),
                    Present = g.Count(a => a.Status == "Present"),
                    Excused = g.Count(a => a.Status == "Excused")
                })
                .ToListAsync();

            var atRisk = rows
                .Select(r =>
                {
                    var considered = r.Total - r.Excused;
                    var pct = considered > 0
                        ? (int)Math.Round((double)r.Present / considered * 100)
                        : 100;
                    return new AtRiskAttendanceResponse
                    {
                        StudentID = r.StudentID,
                        CourseID = r.CourseID,
                        AttendancePercent = pct
                    };
                })
                .Where(r => r.AttendancePercent < threshold)
                .ToList();

            _logger.LogInformation(
                "Internal at-risk lookup returned {Count} rows (threshold={Threshold}%).",
                atRisk.Count, threshold);

            return Ok(atRisk);
        }

        // --- helpers ---
        private IActionResult? ValidateApiKey()
        {
            var expectedKey = _configuration["InternalApi:Key"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                _logger.LogError("InternalApi:Key not configured - refusing internal call.");
                return StatusCode(500, new
                {
                    error = "INTERNAL_API_KEY_NOT_CONFIGURED",
                    message = "Server is misconfigured. Contact an administrator."
                });
            }

            if (!Request.Headers.TryGetValue("X-API-Key", out var key) || key != expectedKey)
            {
                return Unauthorized(new
                {
                    error = "INVALID_API_KEY",
                    message = "This endpoint requires a valid X-API-Key header."
                });
            }
            return null;
        }

        public class AtRiskAttendanceResponse
        {
            public int StudentID { get; set; }
            public int CourseID { get; set; }
            public int AttendancePercent { get; set; }
        }
    }
}
