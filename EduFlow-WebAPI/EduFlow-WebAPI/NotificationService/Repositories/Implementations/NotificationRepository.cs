using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Models;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories.Implementations
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly NotificationDbContext _context;

        public NotificationRepository(NotificationDbContext context)
        {
            _context = context;
        }

        public async Task<Notification?> GetByIdAsync(int id)
            => await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationID == id && !n.IsDeleted);

        public async Task<IEnumerable<Notification>> GetByUserAsync(int userId, bool includeRead = true)
        {
            var query = _context.Notifications
                .Where(n => n.UserID == userId && !n.IsDeleted);

            if (!includeRead)
                query = query.Where(n => n.Status != "Read");

            return await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Notification>> GetUnreadByUserAsync(int userId)
            => await _context.Notifications
                .Where(n => n.UserID == userId && !n.IsDeleted && n.Status != "Read")
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

        public async Task<int> GetUnreadCountAsync(int userId)
            => await _context.Notifications
                .CountAsync(n => n.UserID == userId && !n.IsDeleted && n.Status != "Read");

        public async Task<Notification> AddAsync(Notification notification)
        {
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification;
        }

        public async Task AddRangeAsync(IEnumerable<Notification> notifications)
        {
            _context.Notifications.AddRange(notifications);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Notification notification)
        {
            _context.Notifications.Update(notification);
            await _context.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var n = await _context.Notifications.FindAsync(id);
            if (n != null)
            {
                n.IsDeleted = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
            => await _context.Notifications
                .AnyAsync(n => n.NotificationID == id && !n.IsDeleted);
    }
}
