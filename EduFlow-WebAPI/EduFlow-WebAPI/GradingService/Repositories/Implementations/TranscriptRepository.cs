using GradingService.Data;
using GradingService.Models;
using GradingService.Repositories.Interfaces;

namespace GradingService.Repositories.Implementations
{
    public class TranscriptRepository : ITranscriptRepository
    {
        private readonly GradingDbContext _context;

        public TranscriptRepository(GradingDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Transcript transcript)
        {
            _context.Transcripts.Add(transcript);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Transcript transcript)
        {
            _context.Transcripts.Update(transcript);
            await _context.SaveChangesAsync();
        }

        public Transcript? GetById(int id)
            => _context.Transcripts.Find(id);

        public IEnumerable<Transcript> GetByStudentId(int studentId)
            => _context.Transcripts
                .Where(t => t.StudentID == studentId)
                .OrderByDescending(t => t.Version)
                .ToList();

        public Transcript? GetLatestForStudent(int studentId)
            => _context.Transcripts
                .Where(t => t.StudentID == studentId)
                .OrderByDescending(t => t.Version)
                .FirstOrDefault();

        public int GetMaxVersionForStudent(int studentId)
        {
            var any = _context.Transcripts.Any(t => t.StudentID == studentId);
            if (!any) return 0;

            return _context.Transcripts
                .Where(t => t.StudentID == studentId)
                .Max(t => t.Version);
        }
    }
}
