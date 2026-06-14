using StudentService.DTOs;

namespace StudentService.Services.Interfaces
{
    public interface IStudentService
    {
        Task<IEnumerable<StudentDTO>> GetAllStudentsAsync();
        Task<StudentDTO?> GetStudentByIdAsync(int studentID);
        Task<StudentDTO?> GetStudentByUserIdAsync(int userID);
        Task<StudentDTO?> GetStudentByRollNumberAsync(string rollNumber);
        Task<IEnumerable<StudentDTO>> GetStudentsByDepartmentAsync(int departmentID);
        Task<(bool Success, string Message, StudentDTO? Data)> CreateStudentAsync(CreateStudentDTO dto);
        Task<(bool Success, string Message)> UpdateStudentAsync(int studentID, UpdateStudentDTO dto);

        // Soft status changes — rows are never physically deleted
        Task<(bool Success, string Message)> SuspendStudentAsync(int studentID);
        Task<(bool Success, string Message)> GraduateStudentAsync(int studentID);
    }
}
