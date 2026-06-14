using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceService.Models
{
    /// <summary>
    /// Tuition / fee invoice issued to a student.
    ///
    /// StudentID is a cross-service reference to M2 StudentService — NOT a SQL FK.
    /// Each EduFlow service owns its own DB; cross-service references are plain
    /// integers, validated via HTTP calls when the upstream service is live.
    /// </summary>
    public class Invoice
    {
        [Key]
        public int InvoiceID { get; set; }

        /// <summary>FK to Student in M2 StudentService — cross-service, not enforced by SQL FK.</summary>
        [Required]
        public int StudentID { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(3)]
        public string Currency { get; set; } = "INR";

        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        public DateTime DueDate { get; set; }

        /// <summary>Issued | PartiallyPaid | Paid | Overdue | Cancelled | Refunded</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Issued";

        /// <summary>Optional URL to the rendered PDF invoice (object storage).</summary>
        [MaxLength(500)]
        public string? InvoiceURI { get; set; }

        /// <summary>UserID (from JWT) of the staff member who issued the invoice.</summary>
        public int IssuedBy { get; set; }

        /// <summary>Soft-delete flag — audit history is preserved.</summary>
        public bool IsDeleted { get; set; } = false;

        public DateTime? UpdatedAt { get; set; }
    }
}
