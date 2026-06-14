using GradingService.Models;

namespace GradingService.Repositories.Interfaces
{
    public interface IGradeChangeRequestRepository
    {
        Task AddAsync(GradeChangeRequest request);
        Task UpdateAsync(GradeChangeRequest request);
        GradeChangeRequest? GetById(int id);
        IEnumerable<GradeChangeRequest> GetPending();
        IEnumerable<GradeChangeRequest> GetByGradeId(int gradeId);
        IEnumerable<GradeChangeRequest> GetAll();
        IEnumerable<GradeChangeRequest> GetByRequester(int userId);
    }
}
