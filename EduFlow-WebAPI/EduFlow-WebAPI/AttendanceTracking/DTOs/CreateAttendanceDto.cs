using System.ComponentModel.DataAnnotations;

namespace AttendanceTracking.DTOs
{
    public class CreateAttendanceDto
    {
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
        [RegularExpression("^(Present|Absent|Excused)$",
            ErrorMessage = "Status must be one of: Present, Absent, Excused.")]
        public string Status { get; set; } = string.Empty;
    }
}
