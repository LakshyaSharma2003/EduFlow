namespace GradingService.DTOs
{
    /// <summary>
    /// One line on a transcript — denormalised so the transcript stays
    /// meaningful even if the underlying Grade row changes later.
    /// </summary>
    public class TranscriptCourseEntryDto
    {
        public int EnrollmentID { get; set; }
        public int CourseID { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Semester { get; set; } = string.Empty;
        public decimal MarksObtained { get; set; }
        public string GradeLetter { get; set; } = string.Empty;
        public decimal GradePoints { get; set; }
    }

    /// <summary>
    /// Returned on transcript GET / issuance. CoursesJSON in the DB is
    /// deserialised into Courses for the response.
    /// </summary>
    public class TranscriptResponseDto
    {
        public int TranscriptID { get; set; }
        public int StudentID { get; set; }
        public int Version { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal GPA { get; set; }
        public DateTime IssuedAt { get; set; }
        public int IssuedByFK { get; set; }
        public List<TranscriptCourseEntryDto> Courses { get; set; } = new();
    }

    /// <summary>
    /// Body of POST /api/transcripts — issue a fresh transcript for a student.
    /// </summary>
    public class IssueTranscriptDto
    {
        public int StudentID { get; set; }
    }
}
