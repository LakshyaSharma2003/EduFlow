namespace GradingService.DTOs
{
    /// <summary>
    /// Local thin copy used for course look-ups when issuing a transcript.
    /// Fully aligned with EduFlow.Shared.Contracts.CourseDto — kept here
    /// only because StudentService doesn't ship in the MVP and we may need
    /// graceful degradation when the AcademicClient call fails.
    /// </summary>
    public class CourseLookupDto
    {
        public int CourseID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
    }
}
