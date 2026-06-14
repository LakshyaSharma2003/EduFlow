using GradingService.Models;

namespace GradingService.Repositories.Interfaces
{
    public interface ITranscriptRepository
    {
        Task AddAsync(Transcript transcript);
        Task UpdateAsync(Transcript transcript);
        Transcript? GetById(int id);
        IEnumerable<Transcript> GetByStudentId(int studentId);
        Transcript? GetLatestForStudent(int studentId);

        /// <summary>Highest existing version for a student, or 0 if none.</summary>
        int GetMaxVersionForStudent(int studentId);
    }
}
