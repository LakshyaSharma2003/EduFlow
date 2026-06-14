using CourseCatalogService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseCatalogService.Controllers
{
    // =========================================================================
    //  InternalCourseController
    //  -------------------------------------------------------------------------
    //  Service-to-service endpoints for NotificationService's background
    //  worker. Auth: X-API-Key header (no user JWT).
    //
    //  POST  api/course/internal/summaries  -> bulk CourseID -> code/title
    // =========================================================================
    [ApiController]
    [Route("api/course/internal")]
    [AllowAnonymous]
    public class InternalCourseController : ControllerBase
    {
        private readonly ICourseService _courseService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InternalCourseController> _logger;

        public InternalCourseController(
            ICourseService courseService,
            IConfiguration configuration,
            ILogger<InternalCourseController> logger)
        {
            _courseService = courseService;
            _configuration = configuration;
            _logger = logger;
        }

        // =====================================================================
        //  POST: api/course/internal/summaries
        //  Body: { ids: [1, 2, 3] }
        //  Returns: List of { courseID, code, title }
        // =====================================================================
        [HttpPost("summaries")]
        public async Task<IActionResult> GetCourseSummaries([FromBody] CourseSummariesRequest request)
        {
            var keyCheck = ValidateApiKey();
            if (keyCheck != null) return keyCheck;

            if (request?.Ids == null || request.Ids.Count == 0)
                return Ok(new List<CourseSummaryResponse>());

            var result = new List<CourseSummaryResponse>();
            foreach (var id in request.Ids.Distinct())
            {
                var c = await _courseService.GetByIdAsync(id);
                if (c == null) continue;
                result.Add(new CourseSummaryResponse
                {
                    CourseID = c.CourseID,
                    Code = c.Code,
                    Title = c.Title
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

        public class CourseSummariesRequest
        {
            public List<int> Ids { get; set; } = new();
        }

        public class CourseSummaryResponse
        {
            public int CourseID { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
        }
    }
}
