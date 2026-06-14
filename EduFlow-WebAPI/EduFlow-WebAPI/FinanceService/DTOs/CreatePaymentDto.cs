using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/payment.
    /// StudentID is derived from the linked Invoice; not accepted from the client.
    /// RecordedBy is derived from the JWT.
    /// </summary>
    public class CreatePaymentDto
    {
        [Required]
        public int InvoiceID { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        /// <summary>Cash | Card | BankTransfer | UPI | Cheque | Online</summary>
        [Required]
        [RegularExpression("^(Cash|Card|BankTransfer|UPI|Cheque|Online)$",
            ErrorMessage = "Method must be Cash, Card, BankTransfer, UPI, Cheque, or Online.")]
        public string Method { get; set; } = string.Empty;
    }
}
