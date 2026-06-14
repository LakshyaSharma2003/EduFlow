using FinanceService.DTOs;
using FinanceService.Models;

namespace FinanceService.Services.Interfaces
{
    public interface IScholarshipService
    {
        Task<Scholarship?> GetByIdAsync(int id);
        Task<IEnumerable<Scholarship>> GetByStudentAsync(int studentId);

        Task<Scholarship> CreateAsync(CreateScholarshipDto dto, int awardedBy);
        Task<IEnumerable<Scholarship>> GetAllAsync();
        Task<Scholarship> UpdateAsync(int id, UpdateScholarshipDto dto);
        Task DeleteAsync(int id);
    }
}
