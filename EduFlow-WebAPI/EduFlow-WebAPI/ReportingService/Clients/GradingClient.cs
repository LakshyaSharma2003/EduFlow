using System.Net.Http.Json;
using EduFlow.Shared.Contracts;

namespace ReportingService.Clients;

/// <summary>
/// Calls M6 GradingService to get aggregated grade summary
/// for the academic dashboard.
///
/// JWT pass-through is automatic via JwtForwardingHandler.
/// </summary>
public class GradingClient
{
    private readonly HttpClient _httpClient;

    public GradingClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Calls GET /api/grading/summary on M6 — returns one row per
    /// (Semester, GradeLetter) bucket with count and average marks.
    /// </summary>
    public async Task<List<GradeBucketSummaryDto>> GetGradeSummaryAsync()
    {
        var result = await _httpClient
            .GetFromJsonAsync<List<GradeBucketSummaryDto>>("api/grading/summary");
        return result ?? new List<GradeBucketSummaryDto>();
    }
}
