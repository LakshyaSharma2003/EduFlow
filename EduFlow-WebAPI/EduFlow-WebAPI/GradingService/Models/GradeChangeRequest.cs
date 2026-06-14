using System.ComponentModel.DataAnnotations;

namespace GradingService.Models
{
    /// <summary>
    /// Grade-change workflow with approvals (per spec §4.6).
    ///
    /// When faculty needs to amend a grade after it's been recorded, they
    /// submit a GradeChangeRequest instead of overwriting the Grade row.
    /// A Department Head / Registrar then approves or rejects. Only on
    /// approval does the underlying Grade row update.
    ///
    /// This preserves an immutable audit trail of every grade change ever
    /// requested, which is what accreditation auditors look for.
    /// </summary>
    public class GradeChangeRequest
    {
        [Key]
        public int RequestID { get; set; }

        /// <summary>The Grade being amended.</summary>
        [Required]
        public int GradeID { get; set; }

        /// <summary>Original marks before the change. Snapshotted on submission.</summary>
        [Required]
        [Range(0, 100)]
        public decimal OldMarks { get; set; }

        /// <summary>Original letter grade before the change.</summary>
        [Required]
        [MaxLength(2)]
        public string OldGradeLetter { get; set; } = string.Empty;

        /// <summary>Proposed new marks.</summary>
        [Required]
        [Range(0, 100)]
        public decimal NewMarks { get; set; }

        /// <summary>Proposed new letter (recomputed from NewMarks at submission).</summary>
        [Required]
        [MaxLength(2)]
        public string NewGradeLetter { get; set; } = string.Empty;

        /// <summary>Faculty's justification for the change. Required for audit.</summary>
        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        /// <summary>Faculty UserID who requested.</summary>
        [Required]
        public int RequestedByFK { get; set; }

        public DateTime RequestedAt { get; set; }

        /// <summary>Pending | Approved | Rejected</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        /// <summary>UserID of the approver (Registrar / DepartmentHead). Null until decided.</summary>
        public int? DecidedByFK { get; set; }

        public DateTime? DecidedAt { get; set; }

        /// <summary>Comment from the approver (rejection reason, etc.).</summary>
        [MaxLength(500)]
        public string? DecisionComment { get; set; }
    }
}
