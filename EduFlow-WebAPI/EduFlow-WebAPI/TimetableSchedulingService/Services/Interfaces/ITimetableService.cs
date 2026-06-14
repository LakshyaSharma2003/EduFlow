using TimetableSchedulingService.DTOs;

namespace TimetableSchedulingService.Services
{
    public interface ITimetableService
    {
        Task<IEnumerable<TimetableDTO>> GetAllAsync();
        Task<TimetableDTO?> GetByIdAsync(int id);
        Task<IEnumerable<TimetableDTO>> GetBySemesterAsync(string semester);
        Task<IEnumerable<TimetableDTO>> GetByCourseAsync(int courseId, string? semester = null);
        Task<IEnumerable<TimetableDTO>> GetByFacultyAsync(int facultyId, string? semester = null);
        Task<IEnumerable<TimetableDTO>> GetByRoomAsync(int roomId, string? semester = null);

        Task<TimetableDTO> CreateAsync(CreateTimetableDTO dto);
        Task<TimetableDTO?> UpdateAsync(int id, UpdateTimetableDTO dto);
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Returns any conflicts (faculty, room, time-window) that would prevent
        /// the supplied slot from being scheduled. Empty list = no conflicts.
        /// </summary>
        Task<IEnumerable<TimetableConflictDTO>> CheckConflictsAsync(
            CreateTimetableDTO dto, int? excludeTimetableId = null);

        /// <summary>
        /// Marks all timetable rows for a semester as Published.
        /// </summary>
        Task<int> PublishSemesterAsync(string semester);

        /// <summary>
        /// Best-effort auto-generation: tries to assign each course/faculty
        /// load into available room+time slots without conflicts.
        /// </summary>
        Task<GenerateTimetableResponseDTO> GenerateAsync(GenerateTimetableRequestDTO request);
    }
}
