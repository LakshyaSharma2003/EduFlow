using GradingService.Models;

namespace GradingService.Repositories.Interfaces
{
    public interface IGradeRepository
    {
        Task AddAsync(Grade grade);
        Task UpdateAsync(Grade grade);
        Grade? GetById(int id);
        Grade? GetByEnrollmentId(int enrollmentId);
        bool ExistsForEnrollment(int enrollmentId);

        IEnumerable<Grade> GetByStudentEnrollmentIds(IEnumerable<int> enrollmentIds);
        IEnumerable<Grade> GetBySemester(string semester);
        IEnumerable<Grade> GetAll();
    }
}
