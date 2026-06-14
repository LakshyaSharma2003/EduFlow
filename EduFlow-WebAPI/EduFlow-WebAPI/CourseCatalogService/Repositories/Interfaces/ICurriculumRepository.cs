using CourseCatalogService.Models;

namespace CourseCatalogService.Repositories
{
    public interface ICurriculumRepository
    {
        Task<IEnumerable<Curriculum>> GetAllAsync();
        Task<Curriculum?> GetByIdAsync(int id);
        Task<Curriculum> CreateAsync(Curriculum curriculum);
        Task<Curriculum?> UpdateAsync(int id, Curriculum curriculum);
        Task<bool> DeleteAsync(int id);
    }
}
