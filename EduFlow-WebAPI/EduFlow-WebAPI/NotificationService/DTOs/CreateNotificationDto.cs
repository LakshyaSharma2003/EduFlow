using System.ComponentModel.DataAnnotations;

namespace NotificationService.DTOs
{
    public class CreateNotificationDto
    {
        [Required]
        public int UserID { get; set; }

        public int? EntityID { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        [RegularExpression("^(Low|Medium|High|Critical)$",
            ErrorMessage = "Severity must be Low, Medium, High, or Critical.")]
        public string Severity { get; set; } = "Medium";

        [MaxLength(50)]
        public string? Category { get; set; }

        [MaxLength(500)]
        public string? ActionUrl { get; set; }
    }
}
