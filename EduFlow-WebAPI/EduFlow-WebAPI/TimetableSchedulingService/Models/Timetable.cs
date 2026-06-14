using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimetableSchedulingService.Models
{
    public class Timetable
    {
        [Key]
        public int TimetableID { get; set; }

        public int CourseID { get; set; }

        public int FacultyID { get; set; }

        [ForeignKey("Room")]
        public int RoomID { get; set; }

        [Required]
        [StringLength(15)]
        public string DayOfWeek { get; set; } = string.Empty;

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        [Required]
        [StringLength(20)]
        public string Semester { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Room? Room { get; set; }
    }
}
