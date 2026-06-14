using System.Net.Http.Json;
using EduFlow.Shared.Contracts;

namespace ReportingService.Clients;

/// <summary>
/// Calls M4 FinanceService to get aggregated finance summary
/// for the finance dashboard.
///
/// JWT pass-through is automatic via JwtForwardingHandler.
/// </summary>
public class FinanceClient
{
    private readonly HttpClient _httpClient;

    public FinanceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Calls GET /api/finance/summary on M4 — returns aggregated invoice/payment/scholarship
    /// totals plus per-status invoice breakdown.
    /// </summary>
    public async Task<FinanceSummaryDto?> GetFinanceSummaryAsync()
    {
        return await _httpClient
            .GetFromJsonAsync<FinanceSummaryDto>("api/finance/summary");
    }
}
