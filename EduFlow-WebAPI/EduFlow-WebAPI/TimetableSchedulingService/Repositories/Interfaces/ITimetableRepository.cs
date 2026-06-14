using TimetableSchedulingService.Models;

namespace TimetableSchedulingService.Repositories
{
    public interface ITimetableRepository
    {
        Task<IEnumerable<Timetable>> GetAllAsync();
        Task<Timetable?> GetByIdAsync(int id);
        Task<IEnumerable<Timetable>> GetBySemesterAsync(string semester);
        Task<IEnumerable<Timetable>> GetByCourseAsync(int courseId, string? semester = null);
        Task<IEnumerable<Timetable>> GetByFacultyAsync(int facultyId, string? semester = null);
        Task<IEnumerable<Timetable>> GetByRoomAsync(int roomId, string? semester = null);

        /// <summary>
        /// Returns all timetable rows on a given day/semester that overlap the
        /// supplied [start, end) interval. Used for conflict detection.
        /// </summary>
        Task<IEnumerable<Timetable>> GetOverlappingSlotsAsync(
            string dayOfWeek,
            string semester,
            TimeSpan startTime,
            TimeSpan endTime,
            int? excludeTimetableId = null);

        Task<Timetable> CreateAsync(Timetable timetable);
        Task<Timetable?> UpdateAsync(int id, Timetable timetable);
        Task<bool> DeleteAsync(int id);
    }
}
