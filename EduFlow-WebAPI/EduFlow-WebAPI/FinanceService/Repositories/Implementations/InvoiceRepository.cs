using FinanceService.Data;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Repositories.Implementations
{
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly FinanceDbContext _context;

        public InvoiceRepository(FinanceDbContext context)
        {
            _context = context;
        }

        public async Task<Invoice?> GetByIdAsync(int id)
            => await _context.Invoices
                .FirstOrDefaultAsync(i => i.InvoiceID == id && !i.IsDeleted);

        public async Task<IEnumerable<Invoice>> GetByStudentAsync(int studentId)
            => await _context.Invoices
                .Where(i => i.StudentID == studentId && !i.IsDeleted)
                .OrderByDescending(i => i.IssuedAt)
                .ToListAsync();

        public async Task<IEnumerable<Invoice>> GetUnpaidAsync()
            => await _context.Invoices
                .Where(i => !i.IsDeleted
                         && i.Status != "Paid"
                         && i.Status != "Cancelled"
                         && i.Status != "Refunded")
                .OrderBy(i => i.DueDate)
                .ToListAsync();

        public async Task<IEnumerable<Invoice>> GetOverdueAsync(DateTime asOf)
            => await _context.Invoices
                .Where(i => !i.IsDeleted
                         && i.DueDate < asOf
                         && i.Status != "Paid"
                         && i.Status != "Cancelled"
                         && i.Status != "Refunded")
                .OrderBy(i => i.DueDate)
                .ToListAsync();

        public async Task<IEnumerable<Invoice>> GetAllAsync()
            => await _context.Invoices
                .Where(i => !i.IsDeleted)
                .ToListAsync();

        public async Task<Invoice> AddAsync(Invoice invoice)
        {
            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();
            return invoice;
        }

        public async Task AddRangeAsync(IEnumerable<Invoice> invoices)
        {
            _context.Invoices.AddRange(invoices);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Invoice invoice)
        {
            invoice.UpdatedAt = DateTime.UtcNow;
            _context.Invoices.Update(invoice);
            await _context.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice != null)
            {
                invoice.IsDeleted = true;
                invoice.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
            => await _context.Invoices
                .AnyAsync(i => i.InvoiceID == id && !i.IsDeleted);
    }
}
