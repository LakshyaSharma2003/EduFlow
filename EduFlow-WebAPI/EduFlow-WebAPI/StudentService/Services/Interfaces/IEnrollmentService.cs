using StudentService.DTOs;

namespace StudentService.Services.Interfaces
{
    public interface IEnrollmentService
    {
        Task<IEnumerable<EnrollmentDTO>> GetAllEnrollmentsAsync();
        Task<EnrollmentDTO?> GetEnrollmentByIdAsync(int enrollID);
        Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByStudentAsync(int studentID);
        Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByCourseAsync(int courseID);
        Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsBySemesterAsync(string semester);
        Task<IEnumerable<EnrollmentDTO>> GetEnrollmentsByStudentAndSemesterAsync(int studentID, string semester);

        // Single enrollment — validates StudentID locally and CourseID via M3 HTTP client
        Task<(bool Success, string Message, EnrollmentDTO? Data)> EnrollStudentAsync(CreateEnrollmentDTO dto);

        // Bulk enrollment — one course, many students in a single call
        Task<IEnumerable<BulkEnrollmentResultDTO>> BulkEnrollAsync(BulkEnrollmentDTO dto);

        // Drops a course enrollment — Status transitions to "Dropped"
        Task<(bool Success, string Message)> DropEnrollmentAsync(int enrollID, string? reason);

        // Called by GradingService (M6) to link a Grade to an Enrollment
        Task<(bool Success, string Message)> SetGradeIdAsync(int enrollID, int gradeID);
    }
}
