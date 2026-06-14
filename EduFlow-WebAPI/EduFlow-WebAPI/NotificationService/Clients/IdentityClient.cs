using EduFlow.Shared.Errors;
using System.Net;
using System.Net.Http.Json;
using Serilog;

namespace NotificationService.Clients;

public class IdentityClient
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

    public async Task<bool> UserExistsAsync(int userId)
    {
        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/user/internal/verify/{userId}");
            request.Headers.Add("X-API-Key", ApiKey);

            var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.NotFound) return false;
            if (!response.IsSuccessStatusCode) return false;

            var result = await response.Content.ReadFromJsonAsync<VerifyUserResponse>();
            return result?.Exists == true;
        }
        catch (Exception ex)
        {
            Log.Warning(ex,
                "IdentityService call failed while verifying UserID {UserID}",
                userId);
            return false;
        }
    }

    public async Task EnsureUserExistsAsync(int userId)
    {
        if (!await UserExistsAsync(userId))
        {
            throw new NotFoundException("USER_NOT_FOUND", "User", userId);
        }
    }

    private class VerifyUserResponse
    {
        public bool Exists { get; set; }
        public bool RoleMatch { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
