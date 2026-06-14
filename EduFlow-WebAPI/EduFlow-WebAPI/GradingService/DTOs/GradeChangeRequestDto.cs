using System.ComponentModel.DataAnnotations;

namespace GradingService.DTOs
{
    /// <summary>
    /// Faculty submits this to request a correction to an already-recorded grade.
    /// The Grade row itself is NOT modified at submission time — only on approval.
    /// </summary>
    public class CreateGradeChangeRequestDto
    {
        [Required]
        public int GradeID { get; set; }

        [Required]
        [Range(0, 100)]
        public decimal NewMarks { get; set; }

        [Required]
        [MinLength(10, ErrorMessage = "Reason must be at least 10 characters — required for audit.")]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Registrar / DepartmentHead approves or rejects a pending change request.
    /// </summary>
    public class GradeChangeDecisionDto
    {
        [Required]
        [RegularExpression("^(Approved|Rejected)$",
            ErrorMessage = "Decision must be 'Approved' or 'Rejected'.")]
        public string Decision { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Comment { get; set; }
    }
}
