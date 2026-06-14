using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/scholarship. AwardedBy comes from the JWT.
    /// </summary>
    public class CreateScholarshipDto
    {
        [Required]
        public int StudentID { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProgramName { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }
    }
}
