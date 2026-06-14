using System.Net.Http.Json;
using EduFlow.Shared.Contracts;
using Serilog;

namespace GradingService.Clients
{
    /// <summary>
    /// Calls AcademicService (M5) to resolve CourseID → (Code, Title, Credits)
    /// when building transcript entries.
    ///
    /// JWT pass-through is automatic via JwtForwardingHandler.
    ///
    /// Note: AcademicService doesn't ship in the MVP. Until then this client
    /// returns null and the transcript service substitutes placeholder values
    /// (Code = "C-{CourseID}", Title = "Course {CourseID}", Credits = 3).
    /// </summary>
    public class AcademicClient
    {
        private readonly HttpClient _httpClient;

        public AcademicClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CourseDto?> GetCourseAsync(int courseId)
        {
            try
            {
                Log.Information("Calling AcademicService to fetch CourseID {CourseID}", courseId);

                return await _httpClient
                    .GetFromJsonAsync<CourseDto>($"api/Course/{courseId}");
            }
            catch (Exception ex)
            {
                Log.Warning(ex,
                    "AcademicService unavailable for CourseID {CourseID} — using placeholder data",
                    courseId);
                return null;
            }
        }
    }
}
