using System.ComponentModel.DataAnnotations;

namespace NotificationService.DTOs
{
    /// <summary>
    /// Send a single notification to multiple users at once
    /// (e.g. announcement to all Faculty).
    /// </summary>
    public class BulkNotificationDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one recipient is required.")]
        public List<int> UserIDs { get; set; } = new();
        public int? EntityID { get; set; }
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        [RegularExpression("^(Low|Medium|High|Critical)$")]
        public string Severity { get; set; } = "Medium";

        [MaxLength(50)]
        public string? Category { get; set; }

        [MaxLength(500)]
        public string? ActionUrl { get; set; }
    }
}
