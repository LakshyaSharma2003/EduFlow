using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace StudentService.Controllers
{
    // =========================================================================
    //  InternalEnrollmentController
    //  -------------------------------------------------------------------------
    //  Service-to-service endpoints for the NotificationService background
    //  worker. Auth: X-API-Key header (no user JWT).
    //
    //  GET api/enrollment/internal/open-windows
    //    Currently returns an empty list. The EnrollmentWindow model is not
    //    yet part of the schema; this endpoint is the placeholder so the
    //    background worker has a stable contract to call.
    //
    //    To activate: add an EnrollmentWindow entity + table to StudentService,
    //    then replace the body of GetOpenWindows() to query it and return
    //    pending students per window.
    // =========================================================================
    [ApiController]
    [Route("api/enrollment/internal")]
    [AllowAnonymous]
    public class InternalEnrollmentController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<InternalEnrollmentController> _logger;

        public InternalEnrollmentController(
            IConfiguration configuration,
            ILogger<InternalEnrollmentController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        // =====================================================================
        //  GET: api/enrollment/internal/open-windows
        //  Returns: List of { windowID, semester, deadlineDate, pendingStudentUserIds }
        // =====================================================================
        [HttpGet("open-windows")]
        public IActionResult GetOpenWindows()
        {
            var keyCheck = ValidateApiKey();
            if (keyCheck != null) return keyCheck;

            // TODO: implement EnrollmentWindow entity and replace this stub.
            // The notification worker treats an empty response as "no windows
            // open right now" and logs zero notifications - the deployment
            // remains healthy.
            var windows = new List<EnrollmentWindowResponse>();
            return Ok(windows);
        }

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

        public class EnrollmentWindowResponse
        {
            public int WindowID { get; set; }
            public string Semester { get; set; } = string.Empty;
            public DateTime DeadlineDate { get; set; }
            public List<int> PendingStudentUserIds { get; set; } = new();
        }
    }
}
