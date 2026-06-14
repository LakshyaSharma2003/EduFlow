using CourseCatalogService.DTOs;
using CourseCatalogService.Models;
using CourseCatalogService.Repositories;

namespace CourseCatalogService.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _repository;

        public DepartmentService(IDepartmentRepository repository) => _repository = repository;

        public async Task<IEnumerable<DepartmentDTO>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(MapToDTO);
        }

        public async Task<DepartmentDTO?> GetByIdAsync(int id)
        {
            var dept = await _repository.GetByIdAsync(id);
            return dept == null ? null : MapToDTO(dept);
        }

        public async Task<DepartmentDTO> CreateAsync(CreateDepartmentDTO dto)
        {
            var dept = new Department
            {
                Name = dto.Name,
                Code = dto.Code,
                HOD = dto.HOD,
                Status = dto.Status,
                CreatedAt = DateTime.UtcNow
            };
            return MapToDTO(await _repository.CreateAsync(dept));
        }

        public async Task<DepartmentDTO?> UpdateAsync(int id, UpdateDepartmentDTO dto)
        {
            var dept = new Department
            {
                Name = dto.Name,
                Code = dto.Code,
                HOD = dto.HOD,
                Status = dto.Status
            };
            var updated = await _repository.UpdateAsync(id, dept);
            return updated == null ? null : MapToDTO(updated);
        }

        public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

        private static DepartmentDTO MapToDTO(Department d) => new()
        {
            DeptID = d.DeptID,
            Name = d.Name,
            Code = d.Code,
            HOD = d.HOD,
            Status = d.Status,
            CreatedAt = d.CreatedAt
        };
    }
}
