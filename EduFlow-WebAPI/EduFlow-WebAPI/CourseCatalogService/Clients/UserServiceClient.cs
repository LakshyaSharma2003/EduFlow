using System.Net;

namespace CourseCatalogService.Clients
{
    /// <summary>
    /// Concrete HTTP client implementation for the User Service.
    /// Uses typed HttpClient (injected via IHttpClientFactory).
    /// Base address is configured in Program.cs from appsettings.json.
    /// </summary>
    public class UserServiceClient : IUserServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UserServiceClient> _logger;

        public UserServiceClient(HttpClient httpClient, ILogger<UserServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<bool> UserExistsAsync(int userId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"api/User/{userId}");
                return response.StatusCode == HttpStatusCode.OK;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "UserService unreachable while checking user {UserId}", userId);
                return false;
            }
        }

        public async Task<UserInfo?> GetUserAsync(int userId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"api/User/{userId}");
                if (!response.IsSuccessStatusCode) return null;
                return await response.Content.ReadFromJsonAsync<UserInfo>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "UserService unreachable while fetching user {UserId}", userId);
                return null;
            }
        }
    }
}
