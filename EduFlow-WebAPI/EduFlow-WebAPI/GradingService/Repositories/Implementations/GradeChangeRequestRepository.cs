using GradingService.Data;
using GradingService.Models;
using GradingService.Repositories.Interfaces;

namespace GradingService.Repositories.Implementations
{
    public class GradeChangeRequestRepository : IGradeChangeRequestRepository
    {
        private readonly GradingDbContext _context;

        public GradeChangeRequestRepository(GradingDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(GradeChangeRequest request)
        {
            _context.GradeChangeRequests.Add(request);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(GradeChangeRequest request)
        {
            _context.GradeChangeRequests.Update(request);
            await _context.SaveChangesAsync();
        }

        public GradeChangeRequest? GetById(int id)
            => _context.GradeChangeRequests.Find(id);

        public IEnumerable<GradeChangeRequest> GetPending()
            => _context.GradeChangeRequests
                .Where(r => r.Status == "Pending")
                .OrderBy(r => r.RequestedAt)
                .ToList();

        public IEnumerable<GradeChangeRequest> GetByGradeId(int gradeId)
            => _context.GradeChangeRequests
                .Where(r => r.GradeID == gradeId)
                .OrderByDescending(r => r.RequestedAt)
                .ToList();

        public IEnumerable<GradeChangeRequest> GetByRequester(int userId)
            => _context.GradeChangeRequests
                .Where(r => r.RequestedByFK == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToList();

        public IEnumerable<GradeChangeRequest> GetAll()
            => _context.GradeChangeRequests
                .OrderByDescending(r => r.RequestedAt)
                .ToList();
    }
}
