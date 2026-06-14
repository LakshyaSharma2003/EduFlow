using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for PATCH /api/invoice/{id}. All fields optional — only set ones are applied.
    /// </summary>
    public class UpdateInvoiceDto
    {
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal? Amount { get; set; }

        public DateTime? DueDate { get; set; }

        /// <summary>Issued | PartiallyPaid | Paid | Overdue | Cancelled | Refunded</summary>
        [RegularExpression("^(Issued|PartiallyPaid|Paid|Overdue|Cancelled|Refunded)$",
            ErrorMessage = "Status must be Issued, PartiallyPaid, Paid, Overdue, Cancelled, or Refunded.")]
        public string? Status { get; set; }

        [MaxLength(500)]
        public string? InvoiceURI { get; set; }

        /// <summary>
        /// Payment method used when finance officer manually marks an invoice as Paid.
        /// Creates a matching payment record so it appears in the student's Payment History.
        /// Cash | Card | BankTransfer | UPI | Cheque | Online | DemandDraft
        /// </summary>
        [RegularExpression("^(Cash|Card|BankTransfer|UPI|Cheque|Online|DemandDraft)$",
            ErrorMessage = "PaymentMethod must be Cash, Card, BankTransfer, UPI, Cheque, Online, or DemandDraft.")]
        public string? PaymentMethod { get; set; }
    }
}
