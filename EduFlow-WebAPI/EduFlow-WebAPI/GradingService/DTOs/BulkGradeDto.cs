using System.ComponentModel.DataAnnotations;

namespace GradingService.DTOs
{
    /// <summary>
    /// Bulk grade entry — faculty uploads one row per student in a course.
    /// Mirrors the bulk-attendance import flow in M3.
    /// </summary>
    public class BulkGradeDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one grade record is required.")]
        public List<CreateGradeDto> Records { get; set; } = new();
    }
}
