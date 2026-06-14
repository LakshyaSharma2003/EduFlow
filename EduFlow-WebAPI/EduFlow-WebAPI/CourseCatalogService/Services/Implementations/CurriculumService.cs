using CourseCatalogService.DTOs;
using CourseCatalogService.Models;
using CourseCatalogService.Repositories;

namespace CourseCatalogService.Services
{
    public class CurriculumService : ICurriculumService
    {
        private readonly ICurriculumRepository _repository;

        public CurriculumService(ICurriculumRepository repository) => _repository = repository;

        public async Task<IEnumerable<CurriculumDTO>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(MapToDTO);
        }

        public async Task<CurriculumDTO?> GetByIdAsync(int id)
        {
            var curriculum = await _repository.GetByIdAsync(id);
            return curriculum == null ? null : MapToDTO(curriculum);
        }

        public async Task<CurriculumDTO> CreateAsync(CreateCurriculumDTO dto)
        {
            var curriculum = new Curriculum
            {
                DepartmentID = dto.DepartmentID,
                ProgramName = dto.ProgramName,
                Version = dto.Version,
                CoursesJSON = dto.CoursesJSON,
                EffectiveFrom = dto.EffectiveFrom,
                Status = dto.Status
            };
            return MapToDTO(await _repository.CreateAsync(curriculum));
        }

        public async Task<CurriculumDTO?> UpdateAsync(int id, UpdateCurriculumDTO dto)
        {
            var curriculum = new Curriculum
            {
                DepartmentID = dto.DepartmentID,
                ProgramName = dto.ProgramName,
                Version = dto.Version,
                CoursesJSON = dto.CoursesJSON,
                EffectiveFrom = dto.EffectiveFrom,
                Status = dto.Status
            };
            var updated = await _repository.UpdateAsync(id, curriculum);
            return updated == null ? null : MapToDTO(updated);
        }

        public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

        private static CurriculumDTO MapToDTO(Curriculum c) => new()
        {
            CurriculumID = c.CurriculumID,
            DepartmentID = c.DepartmentID,
            DepartmentName = c.Department?.Name,
            ProgramName = c.ProgramName,
            Version = c.Version,
            CoursesJSON = c.CoursesJSON,
            EffectiveFrom = c.EffectiveFrom,
            Status = c.Status
        };
    }
}
