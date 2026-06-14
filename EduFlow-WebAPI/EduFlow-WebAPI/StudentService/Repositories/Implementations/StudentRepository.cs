using Microsoft.EntityFrameworkCore;
using StudentService.Data;
using StudentService.Models;
using StudentService.Repositories.Interfaces;

namespace StudentService.Repositories.Implementations
{
    public class StudentRepository : IStudentRepository
    {
        private readonly StudentDbContext _context;

        public StudentRepository(StudentDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Student>> GetAllAsync()
        {
            return await _context.Students
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<Student?> GetByIdAsync(int studentID)
        {
            return await _context.Students.FindAsync(studentID);
        }

        public async Task<Student?> GetByUserIdAsync(int userID)
        {
            return await _context.Students
                .FirstOrDefaultAsync(s => s.UserID == userID);
        }

        public async Task<Student?> GetByRollNumberAsync(string rollNumber)
        {
            return await _context.Students
                .FirstOrDefaultAsync(s => s.RollNumber == rollNumber);
        }

        public async Task<IEnumerable<Student>> GetByDepartmentAsync(int departmentID)
        {
            return await _context.Students
                .Where(s => s.DepartmentID == departmentID)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<Student> CreateAsync(Student student)
        {
            _context.Students.Add(student);
            await _context.SaveChangesAsync();
            return student;
        }

        public async Task UpdateAsync(Student student)
        {
            _context.Students.Update(student);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> RollNumberExistsAsync(string rollNumber)
        {
            return await _context.Students.AnyAsync(s => s.RollNumber == rollNumber);
        }

        public async Task<bool> UserIdExistsAsync(int userID)
        {
            return await _context.Students.AnyAsync(s => s.UserID == userID);
        }
    }
}
