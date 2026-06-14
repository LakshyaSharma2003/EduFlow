using System.ComponentModel.DataAnnotations;

namespace NotificationService.DTOs
{
    public class UpdateTaskDto
    {
        [MaxLength(200)]
        public string? Title { get; set; }

        [MaxLength(2000)]
        public string? Description { get; set; }

        [RegularExpression("^(Open|InProgress|Completed|Cancelled)$",
            ErrorMessage = "Status must be Open, InProgress, Completed, or Cancelled.")]
        public string? Status { get; set; }

        [RegularExpression("^(Low|Medium|High|Critical)$")]
        public string? Severity { get; set; }

        public DateTime? DueDate { get; set; }
    }
}
