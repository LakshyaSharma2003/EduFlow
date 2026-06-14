using System.Net.Http.Json;
using Serilog;

namespace TimetableSchedulingService.Clients
{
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
            var info = await FetchAsync(userID, expectedRole);
            if (info == null) return false;

            if (!info.RoleMatch)
            {
                Log.Warning("UserID {UserID} has role '{ActualRole}', expected '{ExpectedRole}'",
                    userID, info.Role, expectedRole);
                return false;
            }
            if (!string.Equals(info.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                Log.Warning("UserID {UserID} has status '{Status}' — assignment blocked",
                    userID, info.Status);
                return false;
            }
            return true;
        }

        public async Task<UserInfoDto?> GetUserInfoAsync(int userID)
        {
            // Pass empty role so RoleMatch returns true regardless — we only want the name.
            var info = await FetchAsync(userID, expectedRole: "");
            if (info == null) return null;
            return new UserInfoDto
            {
                UserID = info.UserID,
                Name = info.Name,
                Role = info.Role
            };
        }

        private async Task<VerifyUserResponse?> FetchAsync(int userID, string expectedRole)
        {
            try
            {
                var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/user/internal/verify/{userID}?role={expectedRole}");
                request.Headers.Add("X-API-Key", ApiKey);

                var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning("IdentityService returned {StatusCode} for UserID {UserID}",
                        (int)response.StatusCode, userID);
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<VerifyUserResponse>();
                if (result == null || !result.Exists)
                {
                    Log.Warning("UserID {UserID} not found in IdentityService", userID);
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "IdentityService call failed for UserID {UserID}", userID);
                return null;
            }
        }

        private class VerifyUserResponse
        {
            public bool Exists { get; set; }
            public bool RoleMatch { get; set; }
            public int UserID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }
    }
}
