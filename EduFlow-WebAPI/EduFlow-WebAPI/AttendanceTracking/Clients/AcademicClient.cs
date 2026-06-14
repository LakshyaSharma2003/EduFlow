using System.Net;
using AttendanceTracking.DTOs;
using Serilog;

namespace AttendanceTracking.Clients
{
    /// <summary>
    /// Calls M5 CourseCatalogService to validate that a CourseID exists
    /// before recording an attendance row.
    ///
    /// JWT pass-through is automatic via JwtForwardingHandler.
    ///
    /// IMPORTANT — M5's route is api/Course/{id} (capital C, singular).
    /// The earlier version of this client called api/courses/{id} (lowercase
    /// plural) which silently 404'd. Same bug pattern was found in M6's
    /// AcademicClient and corrected the same way.
    /// </summary>
    public class AcademicClient
    {
        private readonly HttpClient _httpClient;

        public AcademicClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Returns true if a Course with the given ID exists in M5.
        /// Returns false on 404. Re-throws on other failures.
        /// </summary>
        public async Task<bool> CourseExistsAsync(int courseId)
        {
            Log.Information("AttendanceTracking → CourseCatalogService: verifying CourseID {CourseID}", courseId);

            var response = await _httpClient.GetAsync($"api/Course/{courseId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();
            return true;
        }
    }
}
