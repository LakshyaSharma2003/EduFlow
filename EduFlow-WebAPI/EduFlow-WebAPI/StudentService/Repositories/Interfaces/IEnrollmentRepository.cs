using StudentService.Models;

namespace StudentService.Repositories.Interfaces
{
    public interface IEnrollmentRepository
    {
        Task<IEnumerable<Enrollment>> GetAllAsync();
        Task<Enrollment?> GetByIdAsync(int enrollID);
        Task<IEnumerable<Enrollment>> GetByStudentIdAsync(int studentID);
        Task<IEnumerable<Enrollment>> GetByCourseIdAsync(int courseID);
        Task<IEnumerable<Enrollment>> GetBySemesterAsync(string semester);
        Task<IEnumerable<Enrollment>> GetByStudentAndSemesterAsync(int studentID, string semester);
        Task<Enrollment?> GetByStudentCourseAndSemesterAsync(int studentID, int courseID, string semester);
        Task<Enrollment> CreateAsync(Enrollment enrollment);
        Task UpdateAsync(Enrollment enrollment);
        Task<bool> ExistsAsync(int studentID, int courseID, string semester);
    }
}
