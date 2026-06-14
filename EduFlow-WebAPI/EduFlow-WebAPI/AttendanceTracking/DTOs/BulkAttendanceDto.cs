using System.ComponentModel.DataAnnotations;

namespace AttendanceTracking.DTOs
{
    public class BulkAttendanceDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one record is required.")]
        public List<CreateAttendanceDto> Records { get; set; } = new();
    }
}
