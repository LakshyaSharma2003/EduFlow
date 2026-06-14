using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentService.Services.Interfaces;

namespace StudentService.Controllers
{
    // =========================================================================
    //  InternalStudentController
    //  -------------------------------------------------------------------------
    //  Service-to-service endpoints for the NotificationService background
    //  worker. Auth: X-API-Key header (no user JWT).
    //
    //  POST  api/student/internal/summaries  -> bulk StudentID -> UserID/Name/RollNumber
    // =========================================================================
    [ApiController]
    [Route("api/student/internal")]
    [AllowAnonymous]
    public class InternalStudentController : ControllerBase
    {
        private readonly IStudentService _studentService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InternalStudentController> _logger;

        public InternalStudentController(
            IStudentService studentService,
            IConfiguration configuration,
            ILogger<InternalStudentController> logger)
        {
            _studentService = studentService;
            _configuration = configuration;
            _logger = logger;
        }

        // =====================================================================
        //  POST: api/student/internal/summaries
        //  Body: { ids: [1, 2, 3] }
        //  Returns: List of { studentID, userID, name, rollNumber }
        // =====================================================================
        [HttpPost("summaries")]
        public async Task<IActionResult> GetStudentSummaries([FromBody] StudentSummariesRequest request)
        {
            var keyCheck = ValidateApiKey();
            if (keyCheck != null) return keyCheck;

            if (request?.Ids == null || request.Ids.Count == 0)
                return Ok(new List<StudentSummaryResponse>());

            var result = new List<StudentSummaryResponse>();
            foreach (var id in request.Ids.Distinct())
            {
                var s = await _studentService.GetStudentByIdAsync(id);
                if (s == null) continue;
                result.Add(new StudentSummaryResponse
                {
                    StudentID = s.StudentID,
                    UserID = s.UserID,
                    Name = s.Name,
                    RollNumber = s.RollNumber
                });
            }

            return Ok(result);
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

        public class StudentSummariesRequest
        {
            public List<int> Ids { get; set; } = new();
        }

        public class StudentSummaryResponse
        {
            public int StudentID { get; set; }
            public int UserID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string RollNumber { get; set; } = string.Empty;
        }
    }
}
