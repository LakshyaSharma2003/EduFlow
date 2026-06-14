using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/invoice.
    /// IssuedBy is NOT in the DTO — it's derived from the JWT.
    /// </summary>
    public class CreateInvoiceDto
    {
        [Required]
        public int StudentID { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [MaxLength(3)]
        public string Currency { get; set; } = "INR";

        [Required]
        public DateTime DueDate { get; set; }

        [MaxLength(500)]
        public string? InvoiceURI { get; set; }
    }
}
