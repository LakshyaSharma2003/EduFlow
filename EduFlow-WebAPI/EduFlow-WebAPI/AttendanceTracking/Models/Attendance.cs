using System.ComponentModel.DataAnnotations;

namespace AttendanceTracking.Models
{
    public class Attendance
    {
        [Key]
        public int AttendanceID { get; set; }

        [Required]
        public int StudentID { get; set; }

        [Required]
        public int CourseID { get; set; }

        [Required]
        public DateTime Date { get; set; }

        /// <summary>
        /// Present | Absent | Excused
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// FK to User in IdentityService — the faculty/staff member who recorded this.
        /// Cross-service reference; not enforced by SQL FK.
        /// </summary>
        [Required]
        public int RecordedByFK { get; set; }

        public DateTime RecordedAt { get; set; }
    }
}
