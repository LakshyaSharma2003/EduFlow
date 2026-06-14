using CourseCatalogService.Data;
using CourseCatalogService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseCatalogService.Repositories
{
    public class CourseRepository : ICourseRepository
    {
        private readonly AppDbContext _context;

        public CourseRepository(AppDbContext context) => _context = context;

        public async Task<IEnumerable<Course>> GetAllAsync() =>
            await _context.Courses.Include(c => c.Department).ToListAsync();

        public async Task<Course?> GetByIdAsync(int id) =>
            await _context.Courses.Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.CourseID == id);

        public async Task<Course> CreateAsync(Course course)
        {
            _context.Courses.Add(course);
            await _context.SaveChangesAsync();
            return course;
        }

        public async Task<Course?> UpdateAsync(int id, Course course)
        {
            var existing = await _context.Courses.FindAsync(id);
            if (existing == null) return null;

            existing.Code = course.Code;
            existing.Title = course.Title;
            existing.Credits = course.Credits;
            existing.DepartmentID = course.DepartmentID;
            existing.PrerequisitesJSON = course.PrerequisitesJSON;
            existing.SyllabusURI = course.SyllabusURI;
            existing.Status = course.Status;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return false;
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
