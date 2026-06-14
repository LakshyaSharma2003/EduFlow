using AttendanceTracking.DTOs;
using AttendanceTracking.Models;
using EduFlow.Shared.Contracts;

namespace AttendanceTracking.Services.Interfaces
{
    public interface IAttendanceService
    {
        Task RecordAttendanceAsync(CreateAttendanceDto dto, int recordedBy);

        /// <summary>
        /// Bulk-records attendance after pre-validating every distinct StudentID
        /// and CourseID against M2/M5 once each (not per row). Returns a summary
        /// of inserted / skipped / failed rows so the CSV importer can show the
        /// caller which rows didn't land and why.
        /// </summary>
        Task<BulkAttendanceResult> RecordBulkAttendanceAsync(
            List<CreateAttendanceDto> records, int recordedBy);

        IEnumerable<Attendance> GetByStudent(int studentId);
        IEnumerable<Attendance> GetByCourse(int courseId);
        IEnumerable<Attendance> GetByDateRange(DateTime from, DateTime to);
        double GetAttendancePercentage(int studentId, int courseId);
        bool IsBelowThreshold(int studentId, int courseId, double threshold);

        /// <summary>
        /// Returns aggregated attendance summary (one row per student/course pair).
        /// Consumed by ReportingService for the academic dashboard.
        /// </summary>
        IEnumerable<AttendanceSummaryDto> GetAttendanceSummary();
    }

    /// <summary>
    /// Outcome of a bulk attendance upload. Mirrors GradingService.BulkGradeResult.
    /// </summary>
    public class BulkAttendanceResult
    {
        /// <summary>Number of rows successfully inserted.</summary>
        public int InsertedCount { get; set; }

        /// <summary>Number of rows skipped because attendance already existed for that (student, course, date).</summary>
        public int SkippedCount { get; set; }

        /// <summary>One human-readable line per row that failed validation, with the bad ID and reason.</summary>
        public List<string> Failures { get; set; } = new();
    }
}
