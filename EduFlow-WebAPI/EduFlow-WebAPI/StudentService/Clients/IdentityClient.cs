using System.Net.Http.Json;
using Serilog;

namespace StudentService.Clients
{
    /// <summary>
    /// HTTP client for IdentityService (M1).
    ///
    /// Calls the internal verification endpoint GET api/user/internal/verify/{id}?role={role}
    /// which is authenticated via X-API-Key (not JWT) — this is a service-to-service
    /// call where StudentService has no user token to forward.
    /// </summary>
    public class IdentityClient : IIdentityClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public IdentityClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string ApiKey =>
            _configuration["InternalApi:Key"]
            ?? throw new InvalidOperationException(
                "InternalApi:Key is not configured. Add it to appsettings.json or set the InternalApi__Key env var.");

        public async Task<bool> UserExistsWithRoleAsync(int userID, string expectedRole)
        {
            Log.Information(
                "StudentService → IdentityService: verifying UserID {UserID} has role {Role}",
                userID, expectedRole);

            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/user/internal/verify/{userID}?role={expectedRole}");

                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning(
                        "IdentityService returned {StatusCode} for UserID {UserID}",
                        (int)response.StatusCode, userID);
                    return false;
                }

                var result = await response.Content.ReadFromJsonAsync<VerifyUserResponse>();
                if (result == null) return false;

                if (!result.Exists)
                {
                    Log.Warning("UserID {UserID} not found in IdentityService", userID);
                    return false;
                }

                if (!result.RoleMatch)
                {
                    Log.Warning(
                        "UserID {UserID} has role '{ActualRole}', expected '{ExpectedRole}'",
                        userID, result.Role, expectedRole);
                    return false;
                }

                if (!string.Equals(result.Status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Warning(
                        "UserID {UserID} has status '{Status}' — profile creation blocked",
                        userID, result.Status);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "IdentityService call failed while verifying UserID {UserID}", userID);
                return false;
            }
        }

        // Internal response shape matching what IdentityService returns
        private class VerifyUserResponse
        {
            public bool Exists { get; set; }
            public bool RoleMatch { get; set; }
            public string Role { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }
    }
}
