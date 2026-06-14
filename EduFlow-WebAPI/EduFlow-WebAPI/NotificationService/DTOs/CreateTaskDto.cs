using System.ComponentModel.DataAnnotations;

namespace NotificationService.DTOs
{
    /// <summary>Single-user task creation — assigns to one person.</summary>
    public class CreateTaskDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        public int AssignedToUserID { get; set; }

        [RegularExpression("^(Low|Medium|High|Critical)$",
            ErrorMessage = "Severity must be Low, Medium, High, or Critical.")]
        public string Severity { get; set; } = "Medium";

        public DateTime? DueDate { get; set; }
    }

    /// <summary>
    /// Bulk task creation — assigns the same task to every UserID in the list.
    /// Used by faculty to assign a task to all students in a course+semester at once.
    /// One TaskItem row is created per UserID; they are independent tasks
    /// (each student can complete or update their own task separately).
    /// </summary>
    public class BulkCreateTaskDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        /// <summary>List of UserIDs to assign the task to.</summary>
        [Required]
        [MinLength(1, ErrorMessage = "At least one user must be specified.")]
        public List<int> AssignedToUserIDs { get; set; } = new();

        [RegularExpression("^(Low|Medium|High|Critical)$",
            ErrorMessage = "Severity must be Low, Medium, High, or Critical.")]
        public string Severity { get; set; } = "Medium";

        public DateTime? DueDate { get; set; }
    }

    /// <summary>Per-row outcome of a bulk task creation.</summary>
    public class BulkCreateTaskResult
    {
        public int CreatedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<string> Failures { get; set; } = new();
    }
}
