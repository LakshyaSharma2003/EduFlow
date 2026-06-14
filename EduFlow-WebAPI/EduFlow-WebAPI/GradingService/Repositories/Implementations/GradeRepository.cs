using GradingService.Data;
using GradingService.Models;
using GradingService.Repositories.Interfaces;

namespace GradingService.Repositories.Implementations
{
    public class GradeRepository : IGradeRepository
    {
        private readonly GradingDbContext _context;

        public GradeRepository(GradingDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Grade grade)
        {
            _context.Grades.Add(grade);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Grade grade)
        {
            _context.Grades.Update(grade);
            await _context.SaveChangesAsync();
        }

        public Grade? GetById(int id)
            => _context.Grades.Find(id);

        public Grade? GetByEnrollmentId(int enrollmentId)
            => _context.Grades.FirstOrDefault(g => g.EnrollmentID == enrollmentId);

        public bool ExistsForEnrollment(int enrollmentId)
            => _context.Grades.Any(g => g.EnrollmentID == enrollmentId);

        public IEnumerable<Grade> GetByStudentEnrollmentIds(IEnumerable<int> enrollmentIds)
        {
            // Caller resolves StudentID → EnrollmentIDs via StudentService.
            // Keeping this pure-by-ID makes the repository agnostic of cross-service concerns.
            var ids = enrollmentIds.ToHashSet();
            return _context.Grades.Where(g => ids.Contains(g.EnrollmentID)).ToList();
        }

        public IEnumerable<Grade> GetBySemester(string semester)
            => _context.Grades.Where(g => g.Semester == semester).ToList();

        public IEnumerable<Grade> GetAll()
            => _context.Grades.ToList();
    }
}
