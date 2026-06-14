using NotificationService.Models;

namespace NotificationService.Repositories.Interfaces
{
    public interface INotificationRepository
    {
        Task<Notification?> GetByIdAsync(int id);
        Task<IEnumerable<Notification>> GetByUserAsync(int userId, bool includeRead = true);
        Task<IEnumerable<Notification>> GetUnreadByUserAsync(int userId);
        Task<int> GetUnreadCountAsync(int userId);

        Task<Notification> AddAsync(Notification notification);
        Task AddRangeAsync(IEnumerable<Notification> notifications);
        Task UpdateAsync(Notification notification);
        Task SoftDeleteAsync(int id);

        Task<bool> ExistsAsync(int id);
    }
}
