namespace GradingService.DTOs
{
    /// <summary>
    /// Per-semester GPA breakdown for one student. Computed on demand from
    /// raw Grade rows; not stored.
    /// </summary>
    public class SemesterGpaDto
    {
        public string Semester { get; set; } = string.Empty;
        public int CoursesCount { get; set; }
        public int TotalCredits { get; set; }
        public decimal SemesterGPA { get; set; }
    }

    /// <summary>
    /// Cumulative GPA + per-semester breakdown for one student.
    /// </summary>
    public class StudentGpaSummaryDto
    {
        public int StudentID { get; set; }
        public decimal CumulativeGPA { get; set; }
        public int TotalCoursesGraded { get; set; }
        public int TotalCredits { get; set; }
        public List<SemesterGpaDto> BySemester { get; set; } = new();
    }
}
