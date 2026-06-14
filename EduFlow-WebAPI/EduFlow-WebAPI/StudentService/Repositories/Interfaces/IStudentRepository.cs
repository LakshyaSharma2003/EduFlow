using StudentService.Models;

namespace StudentService.Repositories.Interfaces
{
    public interface IStudentRepository
    {
        Task<IEnumerable<Student>> GetAllAsync();
        Task<Student?> GetByIdAsync(int studentID);
        Task<Student?> GetByUserIdAsync(int userID);
        Task<Student?> GetByRollNumberAsync(string rollNumber);
        Task<IEnumerable<Student>> GetByDepartmentAsync(int departmentID);
        Task<Student> CreateAsync(Student student);
        Task UpdateAsync(Student student);
        Task<bool> RollNumberExistsAsync(string rollNumber);
        Task<bool> UserIdExistsAsync(int userID);
    }
}
