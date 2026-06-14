using FinanceService.Models;

namespace FinanceService.Repositories.Interfaces
{
    public interface IPaymentRepository
    {
        Task<Payment?> GetByIdAsync(int id);
        Task<IEnumerable<Payment>> GetByInvoiceAsync(int invoiceId);
        Task<IEnumerable<Payment>> GetByStudentAsync(int studentId);
        Task<IEnumerable<Payment>> GetAllAsync();

        /// <summary>
        /// Sum of Completed payments (net of refunds) against an invoice — used to
        /// determine paid-in-full vs partial vs unpaid status.
        /// </summary>
        Task<decimal> GetTotalPaidForInvoiceAsync(int invoiceId);

        Task<Payment> AddAsync(Payment payment);
        Task UpdateAsync(Payment payment);
        Task SoftDeleteAsync(int id);

        Task<bool> ExistsAsync(int id);
    }
}
