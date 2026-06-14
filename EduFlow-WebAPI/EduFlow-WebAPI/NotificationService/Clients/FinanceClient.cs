using System.Net.Http.Json;
using Serilog;

namespace NotificationService.Clients;

/// <summary>
/// Cross-service HTTP client: NotificationService -> FinanceService.
/// Endpoint contract: GET /api/invoice/internal/unpaid
///   Returns: UnpaidInvoice[] - StudentID only; caller resolves to UserID
///   via StudentClient.
/// </summary>
public class FinanceClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public FinanceClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    private string ApiKey =>
        _config["InternalApi:Key"]
        ?? throw new InvalidOperationException("InternalApi:Key is not configured.");

    public async Task<List<UnpaidInvoice>> GetUnpaidInvoicesAsync(CancellationToken ct)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/invoice/internal/unpaid");
            request.Headers.Add("X-API-Key", ApiKey);

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning(
                    "FinanceClient: unpaid-invoices endpoint returned {Status}",
                    response.StatusCode);
                return new List<UnpaidInvoice>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<UnpaidInvoice>>(cancellationToken: ct);
            return data ?? new List<UnpaidInvoice>();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "FinanceClient: failed to fetch unpaid invoices.");
            return new List<UnpaidInvoice>();
        }
    }
}

public class UnpaidInvoice
{
    public int InvoiceID { get; set; }
    public int StudentID { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
}
