using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/invoice/bulk — used for per-semester invoice generation.
    /// </summary>
    public class BulkInvoiceDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one invoice is required.")]
        public List<CreateInvoiceDto> Invoices { get; set; } = new();
    }

    /// <summary>
    /// Outcome of a bulk invoice operation.
    /// Mirrors the pattern used by BulkAttendanceResult (AttendanceTracking) and
    /// BulkGradeResult (GradingService) — every bulk endpoint in the system returns
    /// per-row feedback so callers can see exactly which rows succeeded and why others
    /// were rejected, without having to correlate a count against their input list.
    /// </summary>
    public class BulkInvoiceResult
    {
        /// <summary>Number of invoice rows successfully created.</summary>
        public int IssuedCount { get; set; }

        /// <summary>
        /// Number of rows skipped because an identical invoice (same StudentID,
        /// Amount, DueDate) already exists. Not counted as failures.
        /// </summary>
        public int SkippedCount { get; set; }

        /// <summary>
        /// One human-readable line per rejected row, in the format:
        ///   "Row {n} (StudentID {id}): {reason}"
        /// Callers can surface this list directly in their UI or log it for audit.
        /// </summary>
        public List<string> Failures { get; set; } = new();
    }
}
