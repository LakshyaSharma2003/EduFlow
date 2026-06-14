using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceService.Models
{
    /// <summary>
    /// Payment recorded against an Invoice. Multiple payments can be made
    /// against a single invoice (PartiallyPaid -> Paid lifecycle).
    /// </summary>
    public class Payment
    {
        [Key]
        public int PaymentID { get; set; }

        /// <summary>FK to Invoice in this DB — enforced by SQL FK.</summary>
        [Required]
        public int InvoiceID { get; set; }

        /// <summary>FK to Student in M2 StudentService — cross-service, not enforced by SQL FK.</summary>
        [Required]
        public int StudentID { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        /// <summary>Cash | Card | BankTransfer | UPI | Cheque | Online</summary>
        [Required]
        [MaxLength(20)]
        public string Method { get; set; } = string.Empty;

        public DateTime PaidAt { get; set; } = DateTime.UtcNow;

        /// <summary>Pending | Completed | Failed | Refunded</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Completed";

        /// <summary>Refunded amount, accumulated across one or more refund operations.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal RefundedAmount { get; set; } = 0m;

        /// <summary>UserID (from JWT) of the staff member who recorded the payment.</summary>
        public int RecordedBy { get; set; }

        /// <summary>Soft-delete flag — audit history is preserved.</summary>
        public bool IsDeleted { get; set; } = false;

        // Navigation property — used for joins & EF Core graph loading.
        [ForeignKey(nameof(InvoiceID))]
        public Invoice? Invoice { get; set; }
    }
}
