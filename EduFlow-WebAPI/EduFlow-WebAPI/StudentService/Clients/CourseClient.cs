using System.Net.Http.Json;
using System.Text.Json;
using Serilog;

namespace StudentService.Clients
{
    /// <summary>
    /// HTTP client for CourseCatalogService (M3) — Course endpoint.
    ///
    /// Both operations now use the internal verify endpoint (X-API-Key auth):
    ///   - Internal verify  (GET api/Course/internal/verify/{id}):
    ///     Service-to-service, authenticated by X-API-Key header.
    ///     Used for the fast active-check AND to fetch PrerequisitesJSON.
    ///     No JWT forwarding needed — the calling service has none to pass.
    /// </summary>
    public class CourseClient : ICourseClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public CourseClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string ApiKey =>
            _configuration["InternalApi:Key"]
            ?? throw new InvalidOperationException(
                "InternalApi:Key is not configured. Add it to appsettings.json or set the InternalApi__Key env var.");

        // =========================================================
        //  CourseExistsAndActiveAsync
        //  Fast active-check via the internal verify endpoint.
        //  Called on every enrollment attempt before anything is written.
        // =========================================================
        public async Task<bool> CourseExistsAndActiveAsync(int courseID)
        {
            Log.Information(
                "StudentService → CourseCatalogService: verifying CourseID {CourseID} is active",
                courseID);

            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/Course/internal/verify/{courseID}");

                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning(
                        "CourseCatalogService returned {StatusCode} for CourseID {CourseID}",
                        (int)response.StatusCode, courseID);
                    return false;
                }

                var result = await response.Content.ReadFromJsonAsync<VerifyCourseResponse>();
                if (result == null) return false;

                if (!result.Exists)
                {
                    Log.Warning("CourseID {CourseID} not found in CourseCatalogService", courseID);
                    return false;
                }

                if (!result.IsActive)
                {
                    Log.Warning(
                        "CourseID {CourseID} has status '{Status}' — enrollment blocked",
                        courseID, result.Status);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "CourseCatalogService call failed while verifying CourseID {CourseID}", courseID);
                return false;
            }
        }

        // =========================================================
        //  GetPrerequisitesAsync
        //  Fetches the prerequisite CourseID list for a course using
        //  the same internal verify endpoint as CourseExistsAndActiveAsync.
        //
        //  FIX: was calling GET /api/Course/{id} (JWT-protected, [Authorize])
        //  with no Authorization header → 401 → returned null → enrollment
        //  blocked with "CourseCatalogService is unreachable" error.
        //
        //  Now calls GET /api/Course/internal/verify/{id} with X-API-Key
        //  header — same auth pattern already proven by CourseExistsAndActiveAsync.
        //
        //  Returns:
        //    - Empty list   → course exists and has no prerequisites.
        //    - Non-empty    → list of prerequisite CourseIDs that must be
        //                     in Completed status before enrollment is allowed.
        //    - null         → M3 was unreachable or returned an unexpected
        //                     response. Caller hard-fails enrollment.
        // =========================================================
        public async Task<List<int>?> GetPrerequisitesAsync(int courseID)
        {
            Log.Information(
                "StudentService → CourseCatalogService: fetching prerequisites for CourseID {CourseID}",
                courseID);

            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/Course/internal/verify/{courseID}");

                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning(
                        "CourseCatalogService returned {StatusCode} fetching prerequisites for CourseID {CourseID}",
                        (int)response.StatusCode, courseID);
                    return null;
                }

                // FIX: deserialize into VerifyCourseResponse (which now includes
                // PrerequisitesJSON) instead of the old CoursePrerequisiteResponse.
                var result = await response.Content
                    .ReadFromJsonAsync<VerifyCourseResponse>(JsonOpts);

                if (result == null)
                    return null;

                // Null or empty JSON → no prerequisites
                if (string.IsNullOrWhiteSpace(result.PrerequisitesJSON))
                    return new List<int>();

                // PrerequisitesJSON is stored as a JSON array of ints, e.g. [3, 7, 12]
                var ids = JsonSerializer.Deserialize<List<int>>(
                    result.PrerequisitesJSON, JsonOpts);

                return ids ?? new List<int>();
            }
            catch (JsonException ex)
            {
                Log.Error(ex,
                    "Failed to parse PrerequisitesJSON for CourseID {CourseID} — treating as no prerequisites",
                    courseID);
                // Malformed JSON should not silently block enrollment — surface the warning and
                // return an empty list so the registrar can investigate rather than enrollments
                // failing with an opaque error.
                return new List<int>();
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "CourseCatalogService unreachable while fetching prerequisites for CourseID {CourseID}",
                    courseID);
                return null;
            }
        }

        // ── Private response shapes ──────────────────────────────
        // GetPrerequisitesAsync can share a single internal verify call/response shape.
        private class VerifyCourseResponse
        {
            public bool Exists { get; set; }
            public bool IsActive { get; set; }
            public int CourseID { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? PrerequisitesJSON { get; set; }
        }
    }
}
