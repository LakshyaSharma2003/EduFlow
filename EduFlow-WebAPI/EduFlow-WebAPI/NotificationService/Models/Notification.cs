using System.ComponentModel.DataAnnotations;

namespace NotificationService.Models
{
    public class Notification
    {
        [Key]
        public int NotificationID { get; set; }

        /// <summary>
        /// FK to User in IdentityService — recipient of the notification.
        /// Cross-service reference, not enforced by SQL FK.
        /// </summary>
        [Required]
        public int UserID { get; set; }

        public int? EntityID { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Low | Medium | High | Critical
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Severity { get; set; } = "Medium";

        /// <summary>
        /// Pending | Sent | Read | Dismissed
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// Optional category — Academic, Finance, System, etc.
        /// </summary>
        [MaxLength(50)]
        public string? Category { get; set; }

        /// <summary>
        /// Optional URL the user can navigate to (e.g. the related invoice).
        /// </summary>
        [MaxLength(500)]
        public string? ActionUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReadAt { get; set; }

        /// <summary>
        /// Soft-delete flag. Notifications are never hard-deleted so audit history is preserved.
        /// </summary>
        public bool IsDeleted { get; set; } = false;
    }
}
