using FinanceService.Data;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Repositories.Implementations
{
    public class ScholarshipRepository : IScholarshipRepository
    {
        private readonly FinanceDbContext _context;

        public ScholarshipRepository(FinanceDbContext context)
        {
            _context = context;
        }

        public async Task<Scholarship?> GetByIdAsync(int id)
            => await _context.Scholarships
                .FirstOrDefaultAsync(s => s.ScholarshipID == id && !s.IsDeleted);

        public async Task<IEnumerable<Scholarship>> GetByStudentAsync(int studentId)
            => await _context.Scholarships
                .Where(s => s.StudentID == studentId && !s.IsDeleted)
                .OrderByDescending(s => s.AwardedAt)
                .ToListAsync();

        public async Task<IEnumerable<Scholarship>> GetAllAsync()
            => await _context.Scholarships
                .Where(s => !s.IsDeleted)
                .ToListAsync();

        public async Task<Scholarship> AddAsync(Scholarship scholarship)
        {
            _context.Scholarships.Add(scholarship);
            await _context.SaveChangesAsync();
            return scholarship;
        }

        public async Task UpdateAsync(Scholarship scholarship)
        {
            scholarship.UpdatedAt = DateTime.UtcNow;
            _context.Scholarships.Update(scholarship);
            await _context.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var s = await _context.Scholarships.FindAsync(id);
            if (s != null)
            {
                s.IsDeleted = true;
                s.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
            => await _context.Scholarships
                .AnyAsync(s => s.ScholarshipID == id && !s.IsDeleted);
    }
}
