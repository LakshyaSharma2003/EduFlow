using Microsoft.EntityFrameworkCore;
using StudentService.Data;
using StudentService.Models;
using StudentService.Repositories.Interfaces;

namespace StudentService.Repositories.Implementations
{
    public class EnrollmentRepository : IEnrollmentRepository
    {
        private readonly StudentDbContext _context;

        public EnrollmentRepository(StudentDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Enrollment>> GetAllAsync()
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();
        }

        public async Task<Enrollment?> GetByIdAsync(int enrollID)
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .FirstOrDefaultAsync(e => e.EnrollID == enrollID);
        }

        public async Task<IEnumerable<Enrollment>> GetByStudentIdAsync(int studentID)
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.StudentID == studentID)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Enrollment>> GetByCourseIdAsync(int courseID)
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.CourseID == courseID)
                .OrderBy(e => e.Student!.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<Enrollment>> GetBySemesterAsync(string semester)
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.Semester == semester)
                .OrderBy(e => e.Student!.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<Enrollment>> GetByStudentAndSemesterAsync(int studentID, string semester)
        {
            return await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.StudentID == studentID && e.Semester == semester)
                .ToListAsync();
        }

        public async Task<Enrollment?> GetByStudentCourseAndSemesterAsync(int studentID, int courseID, string semester)
        {
            return await _context.Enrollments
                .FirstOrDefaultAsync(e =>
                    e.StudentID == studentID &&
                    e.CourseID  == courseID  &&
                    e.Semester  == semester);
        }

        public async Task<Enrollment> CreateAsync(Enrollment enrollment)
        {
            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();
            return enrollment;
        }

        public async Task UpdateAsync(Enrollment enrollment)
        {
            _context.Enrollments.Update(enrollment);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(int studentID, int courseID, string semester)
        {
            return await _context.Enrollments.AnyAsync(e =>
                e.StudentID == studentID &&
                e.CourseID  == courseID  &&
                e.Semester  == semester);
        }
    }
}
