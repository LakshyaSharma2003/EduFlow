using FinanceService.Models;

namespace FinanceService.Repositories.Interfaces
{
    public interface IScholarshipRepository
    {
        Task<Scholarship?> GetByIdAsync(int id);
        Task<IEnumerable<Scholarship>> GetByStudentAsync(int studentId);
        Task<IEnumerable<Scholarship>> GetAllAsync();

        Task<Scholarship> AddAsync(Scholarship scholarship);
        Task UpdateAsync(Scholarship scholarship);
        Task SoftDeleteAsync(int id);

        Task<bool> ExistsAsync(int id);
    }
}
