using NotificationService.DTOs;
using NotificationService.Models;

namespace NotificationService.Services.Interfaces
{
    public interface INotificationService
    {
        Task<Notification?> GetByIdAsync(int id);
        Task<IEnumerable<Notification>> GetForUserAsync(int userId, bool includeRead = true);
        Task<IEnumerable<Notification>> GetUnreadForUserAsync(int userId);
        Task<int> GetUnreadCountAsync(int userId);

        Task<Notification> CreateAsync(CreateNotificationDto dto);
        Task<int> CreateBulkAsync(BulkNotificationDto dto);

        Task MarkReadAsync(int id);
        Task MarkAllReadAsync(int userId);
        Task DismissAsync(int id);
    }
}
