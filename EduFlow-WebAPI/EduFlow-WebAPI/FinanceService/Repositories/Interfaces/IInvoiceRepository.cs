using FinanceService.Models;

namespace FinanceService.Repositories.Interfaces
{
    public interface IInvoiceRepository
    {
        Task<Invoice?> GetByIdAsync(int id);
        Task<IEnumerable<Invoice>> GetByStudentAsync(int studentId);
        Task<IEnumerable<Invoice>> GetUnpaidAsync();
        Task<IEnumerable<Invoice>> GetOverdueAsync(DateTime asOf);
        Task<IEnumerable<Invoice>> GetAllAsync();

        Task<Invoice> AddAsync(Invoice invoice);
        Task AddRangeAsync(IEnumerable<Invoice> invoices);
        Task UpdateAsync(Invoice invoice);
        Task SoftDeleteAsync(int id);

        Task<bool> ExistsAsync(int id);
    }
}
