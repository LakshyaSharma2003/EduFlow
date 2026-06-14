using CourseCatalogService.DTOs;

namespace CourseCatalogService.Services
{
    public interface ICurriculumService
    {
        Task<IEnumerable<CurriculumDTO>> GetAllAsync();
        Task<CurriculumDTO?> GetByIdAsync(int id);
        Task<CurriculumDTO> CreateAsync(CreateCurriculumDTO dto);
        Task<CurriculumDTO?> UpdateAsync(int id, UpdateCurriculumDTO dto);
        Task<bool> DeleteAsync(int id);
    }
}
