using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for PATCH /api/scholarship/{id}. All fields optional.
    /// </summary>
    public class UpdateScholarshipDto
    {
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal? Amount { get; set; }

        [MaxLength(200)]
        public string? ProgramName { get; set; }

        /// <summary>Active | Awarded | Expired | Revoked</summary>
        [RegularExpression("^(Active|Awarded|Expired|Revoked)$",
            ErrorMessage = "Status must be Active, Awarded, Expired, or Revoked.")]
        public string? Status { get; set; }
    }
}
