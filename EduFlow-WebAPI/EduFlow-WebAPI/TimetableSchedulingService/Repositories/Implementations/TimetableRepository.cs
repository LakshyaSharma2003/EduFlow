using Microsoft.EntityFrameworkCore;
using TimetableSchedulingService.Data;
using TimetableSchedulingService.Models;

namespace TimetableSchedulingService.Repositories
{
    public class TimetableRepository : ITimetableRepository
    {
        private readonly AppDbContext _context;

        public TimetableRepository(AppDbContext context) => _context = context;

        public async Task<IEnumerable<Timetable>> GetAllAsync() =>
            await _context.Timetables.Include(t => t.Room).ToListAsync();

        public async Task<Timetable?> GetByIdAsync(int id) =>
            await _context.Timetables.Include(t => t.Room)
                .FirstOrDefaultAsync(t => t.TimetableID == id);

        public async Task<IEnumerable<Timetable>> GetBySemesterAsync(string semester) =>
            await _context.Timetables.Include(t => t.Room)
                .Where(t => t.Semester == semester)
                .ToListAsync();

        public async Task<IEnumerable<Timetable>> GetByCourseAsync(int courseId, string? semester = null) =>
            await _context.Timetables.Include(t => t.Room)
                .Where(t => t.CourseID == courseId &&
                            (semester == null || t.Semester == semester))
                .ToListAsync();

        public async Task<IEnumerable<Timetable>> GetByFacultyAsync(int facultyId, string? semester = null) =>
            await _context.Timetables.Include(t => t.Room)
                .Where(t => t.FacultyID == facultyId &&
                            (semester == null || t.Semester == semester))
                .ToListAsync();

        public async Task<IEnumerable<Timetable>> GetByRoomAsync(int roomId, string? semester = null) =>
            await _context.Timetables.Include(t => t.Room)
                .Where(t => t.RoomID == roomId &&
                            (semester == null || t.Semester == semester))
                .ToListAsync();

        public async Task<IEnumerable<Timetable>> GetOverlappingSlotsAsync(
            string dayOfWeek,
            string semester,
            TimeSpan startTime,
            TimeSpan endTime,
            int? excludeTimetableId = null)
        {
            // Two intervals [a,b) and [c,d) overlap iff a < d and c < b.
            return await _context.Timetables.Include(t => t.Room)
                .Where(t => t.Semester == semester
                            && t.DayOfWeek == dayOfWeek
                            && t.Status != "Cancelled"
                            && t.StartTime < endTime
                            && startTime < t.EndTime
                            && (excludeTimetableId == null || t.TimetableID != excludeTimetableId))
                .ToListAsync();
        }

        public async Task<Timetable> CreateAsync(Timetable timetable)
        {
            timetable.CreatedAt = DateTime.UtcNow;
            timetable.UpdatedAt = DateTime.UtcNow;
            _context.Timetables.Add(timetable);
            await _context.SaveChangesAsync();
            return timetable;
        }

        public async Task<Timetable?> UpdateAsync(int id, Timetable timetable)
        {
            var existing = await _context.Timetables.FindAsync(id);
            if (existing == null) return null;

            existing.CourseID = timetable.CourseID;
            existing.FacultyID = timetable.FacultyID;
            existing.RoomID = timetable.RoomID;
            existing.DayOfWeek = timetable.DayOfWeek;
            existing.StartTime = timetable.StartTime;
            existing.EndTime = timetable.EndTime;
            existing.Semester = timetable.Semester;
            existing.Status = timetable.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var timetable = await _context.Timetables.FindAsync(id);
            if (timetable == null) return false;
            _context.Timetables.Remove(timetable);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
