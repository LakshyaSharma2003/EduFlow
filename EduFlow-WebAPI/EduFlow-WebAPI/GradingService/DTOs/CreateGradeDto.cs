using System.ComponentModel.DataAnnotations;

namespace GradingService.DTOs
{
    /// <summary>
    /// Faculty submits this when entering a grade for an enrolment.
    /// GradeLetter is NOT accepted from the client — it is computed from
    /// MarksObtained server-side using the standard grading scale.
    /// </summary>
    public class CreateGradeDto
    {
        [Required]
        public int EnrollmentID { get; set; }

        [Required]
        [Range(0, 100, ErrorMessage = "MarksObtained must be between 0 and 100.")]
        public decimal MarksObtained { get; set; }

        [Required]
        [RegularExpression(@"^Semester [1-8]$",
    ErrorMessage = "Semester must look like 'Semester 1' through 'Semester 8'.")]
        public string Semester { get; set; } = string.Empty;
    }
}
