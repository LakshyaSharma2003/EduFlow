using EduFlow.Shared.Contracts;
using FinanceService.DTOs;
using FinanceService.Models;

namespace FinanceService.Services.Interfaces
{
    public interface IInvoiceService
    {
        Task<Invoice?> GetByIdAsync(int id);
        Task<IEnumerable<Invoice>> GetByStudentAsync(int studentId);
        Task<IEnumerable<Invoice>> GetUnpaidAsync();
        Task<IEnumerable<Invoice>> GetOverdueAsync();

        Task<Invoice> CreateAsync(CreateInvoiceDto dto, int issuedBy);
        Task<IEnumerable<Invoice>> GetAllAsync();

        /// <summary>
        /// Creates invoices in bulk. Validates every row individually and
        /// returns a <see cref="BulkInvoiceResult"/> with per-row outcomes.
        /// Unlike single-row CreateAsync, invalid rows are not hard-failed —
        /// they are collected in Failures so the rest of the batch can proceed.
        /// </summary>
        Task<BulkInvoiceResult> CreateBulkAsync(BulkInvoiceDto dto, int issuedBy);

        /// <summary>
        /// updatedBy is the UserID of the finance officer performing the update.
        /// Required to stamp RecordedBy on the auto-created payment record when
        /// status is manually set to Paid.
        /// </summary>
        Task<Invoice> UpdateAsync(int id, UpdateInvoiceDto dto, int updatedBy = 0);

        Task DeleteAsync(int id);

        /// <summary>
        /// Recompute invoice status from its payments.
        /// Called after every Payment add / refund. Pure idempotent.
        /// </summary>
        Task RecalculateStatusAsync(int invoiceId);

        Task<FinanceSummaryDto> GetSummaryAsync(DateTime? from, DateTime? to);
    }
}
