using System.Net.Http.Json;
using EduFlow.Shared.Contracts;

namespace ReportingService.Clients;

/// <summary>
/// Calls M1 IdentityService to read user data.
///
/// Note: This was previously named StudentClient, which was misleading —
/// M1 doesn't store students, it stores users (any role). Students live in
/// M2 StudentService (not yet built).
///
/// JWT pass-through is automatic via JwtForwardingHandler (registered in Program.cs).
/// </summary>
public class IdentityClient
{
    private readonly HttpClient _httpClient;

    public IdentityClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>Returns all users across all roles.</summary>
    public async Task<List<UserDto>> GetAllUsersAsync()
    {
        var result = await _httpClient.GetFromJsonAsync<List<UserDto>>("api/user");
        return result ?? new List<UserDto>();
    }

    /// <summary>Returns users filtered by role (Student, Faculty, etc.).</summary>
    public async Task<List<UserDto>> GetUsersByRoleAsync(string role)
    {
        var result = await _httpClient.GetFromJsonAsync<List<UserDto>>($"api/user/role/{role}");
        return result ?? new List<UserDto>();
    }

    /// <summary>Returns a single user by UserID.</summary>
    public async Task<UserDto?> GetUserByIdAsync(int userId)
    {
        return await _httpClient.GetFromJsonAsync<UserDto>($"api/user/{userId}");
    }
}
