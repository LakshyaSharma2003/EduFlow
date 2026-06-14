using AttendanceTracking.Models;

namespace AttendanceTracking.Repositories.Interfaces
{
    public interface IAttendanceRepository
    {
        Task AddAsync(Attendance attendance);
        Task UpdateAsync(Attendance attendance);

        Attendance? GetById(int id);
        Attendance? GetByStudentCourseDate(int studentId, int courseId, DateTime date);
        bool Exists(int studentId, int courseId, DateTime date);

        double CalculateAttendancePercentage(int studentId, int courseId);

        IEnumerable<Attendance> GetByStudentId(int studentId);
        IEnumerable<Attendance> GetByCourseId(int courseId);
        IEnumerable<Attendance> GetByDateRange(DateTime from, DateTime to);

        /// <summary>
        /// Returns ALL attendance rows so the service can aggregate summaries.
        /// Used by GET /api/attendance/summary which the ReportingService dashboard consumes.
        /// </summary>
        IEnumerable<Attendance> GetAll();
    }
}
