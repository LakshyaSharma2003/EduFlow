using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentService.Models
{
    public class Enrollment
    {
        [Key]
        public int EnrollID { get; set; }

        // FK → Student.StudentID
        public int StudentID { get; set; }

        // FK → CourseID in CurriculumManagement (M3).
        // Validated via CourseClient HTTP call before writing — not a DB-level FK.
        public int CourseID { get; set; }

        // e.g. "Semester 1", "Semester 2"
        [Required]
        [MaxLength(30)]
        public string Semester { get; set; } = string.Empty;

        // Active | Dropped | Completed
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

        // FK → Grade.GradeID in GradingService (M6).
        // Null until grading is complete. Cross-service reference — not a DB-level FK.
        public int? GradeID { get; set; }

        // Navigation property → owning Student
        [ForeignKey("StudentID")]
        public Student? Student { get; set; }
    }
}
