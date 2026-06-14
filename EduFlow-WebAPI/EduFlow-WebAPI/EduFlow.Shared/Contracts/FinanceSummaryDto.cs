namespace EduFlow.Shared.Contracts;

/// <summary>
/// Returned by FinanceService (M4) GET /api/finance/summary.
///
/// Aggregated finance buckets (totals, counts, by-status breakdown).
/// Contains NO PII — suitable for institutional dashboards.
///
/// M8 ReportingService consumes this to populate the finance dashboard.
/// Mirrors the shape pattern of AttendanceSummaryDto and GradeBucketSummaryDto
/// so the dashboard treats finance, attendance, and grading data symmetrically.
/// </summary>
public class FinanceSummaryDto
{
    public decimal TotalInvoiced            { get; set; }
    public decimal TotalCollected           { get; set; }
    public decimal TotalOutstanding         { get; set; }
    public decimal TotalRefunded            { get; set; }
    public decimal TotalScholarshipAwarded  { get; set; }

    public int InvoiceCount        { get; set; }
    public int PaidInvoiceCount    { get; set; }
    public int OverdueInvoiceCount { get; set; }

    public string Currency { get; set; } = "INR";

    /// <summary>
    /// Per-status breakdown — one row per Invoice.Status value present in the data.
    /// </summary>
    public List<InvoiceStatusBucketDto> ByStatus { get; set; } = new();
}

/// <summary>
/// One bucket of the by-status breakdown returned in FinanceSummaryDto.
/// </summary>
public class InvoiceStatusBucketDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Amount { get; set; }
}
