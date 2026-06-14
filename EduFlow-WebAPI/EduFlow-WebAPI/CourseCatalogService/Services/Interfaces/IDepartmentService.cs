using CourseCatalogService.DTOs;

namespace CourseCatalogService.Services
{
    public interface IDepartmentService
    {
        Task<IEnumerable<DepartmentDTO>> GetAllAsync();
        Task<DepartmentDTO?> GetByIdAsync(int id);
        Task<DepartmentDTO> CreateAsync(CreateDepartmentDTO dto);
        Task<DepartmentDTO?> UpdateAsync(int id, UpdateDepartmentDTO dto);
        Task<bool> DeleteAsync(int id);
    }
}
