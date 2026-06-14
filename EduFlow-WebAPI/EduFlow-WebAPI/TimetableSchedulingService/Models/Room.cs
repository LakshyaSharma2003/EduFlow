using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimetableSchedulingService.Models
{
    public class Room
    {
        [Key]
        public int RoomID { get; set; }

        [Required]
        [StringLength(50)]
        public string Building { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public int Capacity { get; set; }

        [Column(TypeName = "text")]
        public string? ResourcesJSON { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";

        public ICollection<Timetable> Timetables { get; set; } = new List<Timetable>();
    }
}
