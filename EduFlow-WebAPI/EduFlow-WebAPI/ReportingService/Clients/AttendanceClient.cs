using System.Net.Http.Json;
using EduFlow.Shared.Contracts;

namespace ReportingService.Clients;

/// <summary>
/// Calls M3 AttendanceTracking to get aggregated attendance summary
/// for the academic dashboard.
///
/// JWT pass-through is automatic via JwtForwardingHandler.
/// </summary>git 
public class AttendanceClient
{
    private readonly HttpClient _httpClient;

    public AttendanceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Calls GET /api/attendance/summary on M3 — returns one row per
    /// (StudentID, CourseID) pair with totals and percentages.
    /// </summary>
    public async Task<List<AttendanceSummaryDto>> GetAttendanceSummaryAsync()
    {
        var result = await _httpClient
            .GetFromJsonAsync<List<AttendanceSummaryDto>>("api/attendance/summary");
        return result ?? new List<AttendanceSummaryDto>();
    }
}
