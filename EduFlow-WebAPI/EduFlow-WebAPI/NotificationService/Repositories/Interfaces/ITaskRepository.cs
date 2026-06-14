using NotificationService.Models;

namespace NotificationService.Repositories.Interfaces
{
    public interface ITaskRepository
    {
        Task<TaskItem?> GetByIdAsync(int id);
        Task<IEnumerable<TaskItem>> GetAssignedToUserAsync(int userId, bool includeCompleted = true);
        Task<IEnumerable<TaskItem>> GetCreatedByUserAsync(int userId);
        Task<IEnumerable<TaskItem>> GetOverdueAsync(int userId);
        Task<IEnumerable<TaskItem>> GetAllAsync();

        Task<TaskItem> AddAsync(TaskItem task);
        Task UpdateAsync(TaskItem task);
        Task SoftDeleteAsync(int id);

        Task<bool> ExistsAsync(int id);
    }
}
