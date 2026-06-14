using System.Net.Http.Json;
using Serilog;

namespace TimetableSchedulingService.Clients
{
    public class CourseClient : ICourseClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public CourseClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string ApiKey =>
            _configuration["InternalApi:Key"]
            ?? throw new InvalidOperationException(
                "InternalApi:Key is not configured. Add it to appsettings.json or set the InternalApi__Key env var.");

        public async Task<bool> CourseExistsAndActiveAsync(int courseID)
        {
            var info = await FetchAsync(courseID);
            return info != null && info.IsActive;
        }

        public async Task<CourseInfoDto?> GetCourseInfoAsync(int courseID)
        {
            var info = await FetchAsync(courseID);
            if (info == null) return null;
            return new CourseInfoDto
            {
                CourseID = info.CourseID,
                Code = info.Code,
                Title = info.Title
            };
        }

        // Single underlying call — both public methods reuse this.
        private async Task<VerifyCourseResponse?> FetchAsync(int courseID)
        {
            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/Course/internal/verify/{courseID}");
                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning("CourseCatalogService returned {StatusCode} for CourseID {CourseID}",
                        (int)response.StatusCode, courseID);
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<VerifyCourseResponse>();
                if (result == null || !result.Exists)
                {
                    Log.Warning("CourseID {CourseID} not found in CourseCatalogService", courseID);
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "CourseCatalogService call failed for CourseID {CourseID}", courseID);
                return null;
            }
        }

        private class VerifyCourseResponse
        {
            public bool Exists { get; set; }
            public bool IsActive { get; set; }
            public int CourseID { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }
    }
}
