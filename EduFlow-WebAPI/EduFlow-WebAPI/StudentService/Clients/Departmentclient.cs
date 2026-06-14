using System.Net.Http.Json;
using Serilog;

namespace StudentService.Clients
{
    /// <summary>
    /// HTTP client for CourseCatalogService (M3) — Department endpoint.
    /// Calls the internal verify endpoint which uses X-API-Key instead of JWT.
    /// </summary>
    public class DepartmentClient : IDepartmentClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public DepartmentClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string ApiKey =>
            _configuration["InternalApi:Key"]
            ?? throw new InvalidOperationException(
                "InternalApi:Key is not configured. Add it to appsettings.json or set the InternalApi__Key env var.");

        public async Task<bool> DepartmentExistsAndActiveAsync(int departmentID)
        {
            Log.Information(
                "StudentService → CourseCatalogService: verifying DepartmentID {DepartmentID} is active",
                departmentID);

            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/Department/internal/verify/{departmentID}");

                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning(
                        "CourseCatalogService returned {StatusCode} for DepartmentID {DepartmentID}",
                        (int)response.StatusCode, departmentID);
                    return false;
                }

                var result = await response.Content.ReadFromJsonAsync<VerifyDepartmentResponse>();
                if (result == null) return false;

                if (!result.Exists)
                {
                    Log.Warning("DepartmentID {DepartmentID} not found in CourseCatalogService", departmentID);
                    return false;
                }

                if (!result.IsActive)
                {
                    Log.Warning(
                        "DepartmentID {DepartmentID} has status '{Status}' — student creation blocked",
                        departmentID, result.Status);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "CourseCatalogService call failed while verifying DepartmentID {DepartmentID}",
                    departmentID);
                return false;
            }
        }

        public async Task<string?> GetDepartmentNameAsync(int departmentID)
        {
            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/Department/internal/verify/{departmentID}");

                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode) return null;

                var result = await response.Content.ReadFromJsonAsync<VerifyDepartmentResponse>();
                return result?.Name;
            }
            catch (Exception ex)
            {
                Log.Warning(ex,
                    "Could not fetch department name for DepartmentID {DepartmentID}", departmentID);
                return null;
            }
        }

        private class VerifyDepartmentResponse
        {
            public bool Exists { get; set; }
            public bool IsActive { get; set; }
            public int DeptID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }
    }
}
