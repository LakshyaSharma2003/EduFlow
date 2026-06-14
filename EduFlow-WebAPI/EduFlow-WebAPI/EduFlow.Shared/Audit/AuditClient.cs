using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EduFlow.Shared.Audit;

/// <summary>
/// Sends audit log entries to IdentityService (POST /api/auditlog).
/// Inject this into any controller that performs write operations.
///
/// FIRE-AND-FORGET DESIGN:
/// Audit logging must NEVER block or fail the main operation.
/// All exceptions are swallowed and logged to Serilog only.
///
/// AUTH: sends X-API-Key header (InternalApi:Key from config).
/// The POST /api/auditlog endpoint accepts either X-API-Key or a valid JWT,
/// so this works for both cross-service calls and Swagger testing.
///
/// HOW TO REGISTER (in each service's Program.cs):
///     builder.Services.AddHttpClient&lt;AuditClient&gt;(client =>
///     {
///         client.BaseAddress = new Uri(
///             builder.Configuration["ServiceUrls:IdentityService"]!);
///     });
///     // No JwtForwardingHandler needed — uses X-API-Key instead
///
/// HOW TO USE (in a controller):
///     await _audit.LogAsync(CurrentUserID, "CREATE", "Student", student.StudentID,
///         $"Registrar created student profile for UserID {dto.UserID}");
/// </summary>
public class AuditClient
{
    private readonly HttpClient _http;
    private readonly ILogger<AuditClient> _logger;
    private readonly string? _apiKey;

    public AuditClient(HttpClient http, ILogger<AuditClient> logger, IConfiguration config)
    {
        _http = http;
        _logger = logger;
        _apiKey = config["InternalApi:Key"];
    }

    /// <summary>
    /// Posts one audit entry to IdentityService.
    /// Never throws — failure is logged and silently absorbed.
    /// </summary>
    public async Task LogAsync(
        int userID,
        string action,
        string resourceType,
        int? resourceID = null,
        string? details = null)
    {
        try
        {
            var payload = new
            {
                UserID = userID,
                Action = action,
                ResourceType = resourceType,
                ResourceID = resourceID,
                Details = details
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "api/auditlog")
            {
                Content = JsonContent.Create(payload)
            };

            // Attach internal API key so the endpoint accepts this service-to-service call
            if (!string.IsNullOrEmpty(_apiKey))
                request.Headers.Add("X-API-Key", _apiKey);

            var response = await _http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AuditClient: POST /api/auditlog returned {Status} for Action={Action} " +
                    "ResourceType={ResourceType} ResourceID={ResourceID}",
                    (int)response.StatusCode, action, resourceType, resourceID);
            }
        }
        catch (Exception ex)
        {
            // Never let audit failure crash the caller
            _logger.LogError(ex,
                "AuditClient: Failed to post audit log. Action={Action} ResourceType={ResourceType} " +
                "UserID={UserID} ResourceID={ResourceID}",
                action, resourceType, userID, resourceID);
        }
    }
}
