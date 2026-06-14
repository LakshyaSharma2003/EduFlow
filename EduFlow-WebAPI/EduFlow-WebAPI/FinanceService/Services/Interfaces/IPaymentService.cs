using FinanceService.DTOs;
using FinanceService.Models;

namespace FinanceService.Services.Interfaces
{
    public interface IPaymentService
    {
        Task<Payment?> GetByIdAsync(int id);
        Task<IEnumerable<Payment>> GetByInvoiceAsync(int invoiceId);
        Task<IEnumerable<Payment>> GetByStudentAsync(int studentId);
        Task<IEnumerable<Payment>> GetAllAsync();

        Task<Payment> CreateAsync(CreatePaymentDto dto, int recordedBy);
        Task<Payment> RefundAsync(int paymentId, RefundPaymentDto dto);

        /// <summary>
        /// Marks a payment as Reconciled — bank-confirmed by a finance officer.
        /// Status transition: Completed -> Reconciled (one-way).
        /// </summary>
        Task<Payment> ReconcileAsync(int paymentId, ReconcilePaymentDto dto);
    }
}
