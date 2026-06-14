using NotificationService.DTOs;
using NotificationService.Models;

namespace NotificationService.Services.Interfaces
{
    public interface ITaskService
    {
        Task<TaskItem?> GetByIdAsync(int id);
        Task<IEnumerable<TaskItem>> GetAssignedToUserAsync(int userId, bool includeCompleted = true);
        Task<IEnumerable<TaskItem>> GetCreatedByUserAsync(int userId);
        Task<IEnumerable<TaskItem>> GetOverdueAsync(int userId);
        Task<IEnumerable<TaskItem>> GetAllAsync();

        Task<TaskItem> CreateAsync(CreateTaskDto dto, int createdByUserId);

        /// <summary>
        /// Creates one TaskItem per UserID in dto.AssignedToUserIDs.
        /// Used by faculty to assign the same task to all students in a course/semester.
        /// </summary>
        Task<BulkCreateTaskResult> CreateBulkAsync(BulkCreateTaskDto dto, int createdByUserId);

        Task UpdateAsync(int id, UpdateTaskDto dto);
        Task DeleteAsync(int id);
    }
}
