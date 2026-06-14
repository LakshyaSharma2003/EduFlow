using FinanceService.Data;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Repositories.Implementations
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly FinanceDbContext _context;

        public PaymentRepository(FinanceDbContext context)
        {
            _context = context;
        }

        public async Task<Payment?> GetByIdAsync(int id)
            => await _context.Payments
                .FirstOrDefaultAsync(p => p.PaymentID == id && !p.IsDeleted);

        public async Task<IEnumerable<Payment>> GetByInvoiceAsync(int invoiceId)
            => await _context.Payments
                .Where(p => p.InvoiceID == invoiceId && !p.IsDeleted)
                .OrderByDescending(p => p.PaidAt)
                .ToListAsync();

        public async Task<IEnumerable<Payment>> GetByStudentAsync(int studentId)
            => await _context.Payments
                .Where(p => p.StudentID == studentId && !p.IsDeleted)
                .OrderByDescending(p => p.PaidAt)
                .ToListAsync();

        public async Task<IEnumerable<Payment>> GetAllAsync()
            => await _context.Payments
                .Where(p => !p.IsDeleted)
                .ToListAsync();

        public async Task<decimal> GetTotalPaidForInvoiceAsync(int invoiceId)
        {
            // Net of refunds. Failed payments don't count.
            return await _context.Payments
                .Where(p => p.InvoiceID == invoiceId
                         && !p.IsDeleted
                         && (p.Status == "Completed" || p.Status == "Refunded"))
                .SumAsync(p => p.Amount - p.RefundedAmount);
        }

        public async Task<Payment> AddAsync(Payment payment)
        {
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();
            return payment;
        }

        public async Task UpdateAsync(Payment payment)
        {
            _context.Payments.Update(payment);
            await _context.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment != null)
            {
                payment.IsDeleted = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
            => await _context.Payments
                .AnyAsync(p => p.PaymentID == id && !p.IsDeleted);
    }
}
