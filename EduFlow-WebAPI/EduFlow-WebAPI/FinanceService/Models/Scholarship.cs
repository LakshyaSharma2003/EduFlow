using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceService.Models
{
    /// <summary>
    /// Scholarship / financial aid awarded to a student.
    /// </summary>
    public class Scholarship
    {
        [Key]
        public int ScholarshipID { get; set; }

        /// <summary>FK to Student in M2 StudentService — cross-service, not enforced by SQL FK.</summary>
        [Required]
        public int StudentID { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProgramName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public DateTime AwardedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Active | Awarded | Expired | Revoked</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        /// <summary>UserID (from JWT) of the staff member who awarded the scholarship.</summary>
        public int AwardedBy { get; set; }

        /// <summary>Soft-delete flag — audit history is preserved.</summary>
        public bool IsDeleted { get; set; } = false;

        public DateTime? UpdatedAt { get; set; }
    }
}
