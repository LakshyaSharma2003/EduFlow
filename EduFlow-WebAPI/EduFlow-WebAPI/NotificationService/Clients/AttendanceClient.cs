using System.Net.Http.Json;
using Serilog;

namespace NotificationService.Clients;

/// <summary>
/// Cross-service HTTP client: NotificationService -> AttendanceTrackingService.
/// Uses X-API-Key (no user JWT - this is a background flow).
///
/// Endpoint contract: GET /api/attendance/internal/at-risk?threshold=75
///   Returns: AtRiskAttendance[] - just IDs and percentage.
///   Resolution of StudentID -> UserID and CourseID -> code/title happens
///   inside the trigger via StudentClient.
/// </summary>
public class AttendanceClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public AttendanceClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    private string ApiKey =>
        _config["InternalApi:Key"]
        ?? throw new InvalidOperationException("InternalApi:Key is not configured.");

    public async Task<List<AtRiskAttendance>> GetAtRiskStudentsAsync(int threshold, CancellationToken ct)
    {
        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/attendance/internal/at-risk?threshold={threshold}");
            request.Headers.Add("X-API-Key", ApiKey);

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning(
                    "AttendanceClient: at-risk endpoint returned {Status}",
                    response.StatusCode);
                return new List<AtRiskAttendance>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<AtRiskAttendance>>(cancellationToken: ct);
            return data ?? new List<AtRiskAttendance>();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "AttendanceClient: failed to fetch at-risk students.");
            return new List<AtRiskAttendance>();
        }
    }
}

public class AtRiskAttendance
{
    public int StudentID { get; set; }
    public int CourseID { get; set; }
    public int AttendancePercent { get; set; }
}
