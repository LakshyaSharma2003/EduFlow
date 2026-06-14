namespace EduFlow.Shared.Contracts;

/// <summary>
/// Returned by GradingService (M6) GET /api/grading/summary.
///
/// One row per (Semester, GradeLetter) pair. The endpoint computes this
/// from the raw Grade rows so M8 can power its academic dashboard
/// without hitting M6 once per student.
///
/// Mirrors the shape of AttendanceSummaryDto so the academic dashboard
/// treats grading and attendance data symmetrically.
/// </summary>
public class GradeBucketSummaryDto
{
    public string Semester { get; set; } = string.Empty;
    public string GradeLetter { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal AverageMarks { get; set; }
}
