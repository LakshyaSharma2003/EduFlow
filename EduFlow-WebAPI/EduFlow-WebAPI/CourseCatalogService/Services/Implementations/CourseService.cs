using CourseCatalogService.DTOs;
using CourseCatalogService.Models;
using CourseCatalogService.Repositories;

namespace CourseCatalogService.Services
{
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _repository;

        public CourseService(ICourseRepository repository) => _repository = repository;

        public async Task<IEnumerable<CourseDTO>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(MapToDTO);
        }

        public async Task<CourseDTO?> GetByIdAsync(int id)
        {
            var course = await _repository.GetByIdAsync(id);
            return course == null ? null : MapToDTO(course);
        }

        public async Task<CourseDTO> CreateAsync(CreateCourseDTO dto)
        {
            var course = new Course
            {
                Code = dto.Code,
                Title = dto.Title,
                Credits = dto.Credits,
                DepartmentID = dto.DepartmentID,
                PrerequisitesJSON = dto.PrerequisitesJSON,
                SyllabusURI = dto.SyllabusURI,
                Status = dto.Status
            };
            return MapToDTO(await _repository.CreateAsync(course));
        }

        public async Task<CourseDTO?> UpdateAsync(int id, UpdateCourseDTO dto)
        {
            var course = new Course
            {
                Code = dto.Code,
                Title = dto.Title,
                Credits = dto.Credits,
                DepartmentID = dto.DepartmentID,
                PrerequisitesJSON = dto.PrerequisitesJSON,
                SyllabusURI = dto.SyllabusURI,
                Status = dto.Status
            };
            var updated = await _repository.UpdateAsync(id, course);
            return updated == null ? null : MapToDTO(updated);
        }

        public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

        private static CourseDTO MapToDTO(Course c) => new()
        {
            CourseID = c.CourseID,
            Code = c.Code,
            Title = c.Title,
            Credits = c.Credits,
            DepartmentID = c.DepartmentID,
            DepartmentName = c.Department?.Name,
            PrerequisitesJSON = c.PrerequisitesJSON,
            SyllabusURI = c.SyllabusURI,
            Status = c.Status
        };
    }
}
 