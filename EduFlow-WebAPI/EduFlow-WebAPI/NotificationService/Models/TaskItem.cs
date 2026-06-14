using System.ComponentModel.DataAnnotations;

namespace NotificationService.Models
{
    /// <summary>
    /// Tasks assigned to users in the system. Named TaskItem to avoid clashing
    /// with System.Threading.Tasks.Task. Database table is still named "Tasks".
    /// </summary>
    public class TaskItem
    {
        [Key]
        public int TaskID { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        /// <summary>
        /// FK to User in IdentityService — who must do this task.
        /// </summary>
        [Required]
        public int AssignedToUserID { get; set; }

        /// <summary>
        /// FK to User in IdentityService — who created/assigned this task.
        /// </summary>
        [Required]
        public int CreatedByUserID { get; set; }

        /// <summary>
        /// Open | InProgress | Completed | Cancelled
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Open";

        /// <summary>
        /// Low | Medium | High | Critical
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Severity { get; set; } = "Medium";

        public DateTime? DueDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        public bool IsDeleted { get; set; } = false;
    }
}
