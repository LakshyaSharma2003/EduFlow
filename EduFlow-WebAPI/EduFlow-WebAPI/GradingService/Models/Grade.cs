using System.ComponentModel.DataAnnotations;

namespace GradingService.Models
{
    /// <summary>
    /// One Grade row per Enrolment. The EnrollmentID is the foreign-key handle
    /// back to M2 (StudentService). It is NOT enforced as a SQL FK because
    /// StudentService owns its own database — cross-service reference only.
    /// </summary>
    public class Grade
    {
        [Key]
        public int GradeID { get; set; }

        /// <summary>
        /// FK to Enrolment in StudentService (M2). One enrolment → one grade.
        /// </summary>
        [Required]
        public int EnrollmentID { get; set; }

        /// <summary>
        /// Raw marks (0–100). Decimal so half-marks are possible.
        /// </summary>
        [Required]
        [Range(0, 100)]
        public decimal MarksObtained { get; set; }

        /// <summary>
        /// Letter grade derived from MarksObtained.
        /// A+ | A | B+ | B | C+ | C | D | F | I (incomplete) | W (withdrawn)
        /// </summary>
        [Required]
        [MaxLength(2)]
        public string GradeLetter { get; set; } = string.Empty;

        /// <summary>e.g. "Semester 1", "Semester 2"</summary>
        [Required]
        [MaxLength(20)]
        public string Semester { get; set; } = string.Empty;

        /// <summary>
        /// FK to User in IdentityService — the faculty member who recorded the grade.
        /// Cross-service reference; not enforced by SQL FK.
        /// </summary>
        [Required]
        public int RecordedByFK { get; set; }

        public DateTime RecordedAt { get; set; }
    }
}
