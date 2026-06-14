using CourseCatalogService.Data;
using CourseCatalogService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseCatalogService.Repositories
{
    public class CurriculumRepository : ICurriculumRepository
    {
        private readonly AppDbContext _context;

        public CurriculumRepository(AppDbContext context) => _context = context;

        public async Task<IEnumerable<Curriculum>> GetAllAsync() =>
            await _context.Curricula.Include(c => c.Department).ToListAsync();

        public async Task<Curriculum?> GetByIdAsync(int id) =>
            await _context.Curricula.Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.CurriculumID == id);

        public async Task<Curriculum> CreateAsync(Curriculum curriculum)
        {
            _context.Curricula.Add(curriculum);
            await _context.SaveChangesAsync();
            return curriculum;
        }

        public async Task<Curriculum?> UpdateAsync(int id, Curriculum curriculum)
        {
            var existing = await _context.Curricula.FindAsync(id);
            if (existing == null) return null;

            existing.DepartmentID = curriculum.DepartmentID;
            existing.ProgramName = curriculum.ProgramName;
            existing.Version = curriculum.Version;
            existing.CoursesJSON = curriculum.CoursesJSON;
            existing.EffectiveFrom = curriculum.EffectiveFrom;
            existing.Status = curriculum.Status;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var curriculum = await _context.Curricula.FindAsync(id);
            if (curriculum == null) return false;
            _context.Curricula.Remove(curriculum);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
