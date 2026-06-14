using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/payment/{id}/refund. Supports partial refunds.
    /// </summary>
    public class RefundPaymentDto
    {
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Refund amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }
    }
}
