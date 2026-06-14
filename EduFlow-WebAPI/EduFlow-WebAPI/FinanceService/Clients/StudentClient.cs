using EduFlow.Shared.Contracts;
using System.Net.Http.Json;

namespace FinanceService.Clients
{
    /// <summary>
    /// Calls M2 StudentService to validate that a StudentID exists before
    /// issuing an invoice or scholarship.
    ///
    /// JWT pass-through is automatic via JwtForwardingHandler.
    ///
    /// NOTE — currently NOT wired into Program.cs because M2 is still in progress.
    /// When M2 ships, uncomment the AddHttpClient block in Program.cs and the
    /// validation calls in InvoiceService.CreateAsync / ScholarshipService.CreateAsync.
    /// </summary>
    public class StudentClient
    {
        private readonly HttpClient _httpClient;

        public StudentClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Returns true if a Student with the given ID exists in M2.
        /// Returns false on 404. Re-throws on other failures so the caller's
        /// upstream-unavailable middleware kicks in.
        /// </summary>
        public async Task<bool> StudentExistsAsync(int studentId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"api/student/{studentId}");
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return false;

                response.EnsureSuccessStatusCode();
                return true;
            }
            catch (HttpRequestException)
            {
                // Bubble up so ExceptionMiddleware emits UPSTREAM_UNAVAILABLE.
                throw;
            }
        }

        /// <summary>
        /// Calls GET /api/student/me — returns the StudentID of the authenticated
        /// student via JWT pass-through, or null if not found / not a Student.
        /// Used for self-access checks in Student-accessible endpoints.
        /// </summary>
        public async Task<int?> GetMyStudentIdAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/student/me");
                if (!response.IsSuccessStatusCode)
                    return null;

                var student = await response.Content.ReadFromJsonAsync<StudentDto>();
                return student?.StudentID;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Pulls the full student profile. Used when an endpoint needs more
        /// than just existence (e.g. denormalising student name on an invoice PDF).
        /// </summary>
        public async Task<StudentDto?> GetStudentAsync(int studentId)
        {
            var response = await _httpClient.GetAsync($"api/student/{studentId}");
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<StudentDto>();
        }
    }
}
