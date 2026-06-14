using EduFlow.Shared.Errors;
using NotificationService.DTOs;
using NotificationService.Models;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services.Implementations
{
    public class NotificationServiceImpl : INotificationService
    {
        private readonly INotificationRepository _repository;
        private readonly NotificationService.Clients.IdentityClient _identityClient;

        public NotificationServiceImpl(
            INotificationRepository repository,
            NotificationService.Clients.IdentityClient identityClient)
        {
            _repository = repository;
            _identityClient = identityClient;
        }

        public async Task<Notification?> GetByIdAsync(int id)
            => await _repository.GetByIdAsync(id);

        public async Task<IEnumerable<Notification>> GetForUserAsync(int userId, bool includeRead = true)
            => await _repository.GetByUserAsync(userId, includeRead);

        public async Task<IEnumerable<Notification>> GetUnreadForUserAsync(int userId)
            => await _repository.GetUnreadByUserAsync(userId);

        public async Task<int> GetUnreadCountAsync(int userId)
            => await _repository.GetUnreadCountAsync(userId);

        public async Task<Notification> CreateAsync(CreateNotificationDto dto)
        {
            // Validate the recipient user actually exists in M1.
            await _identityClient.EnsureUserExistsAsync(dto.UserID);

            var notification = new Notification
            {
                UserID = dto.UserID,
                EntityID = dto.EntityID,
                Title = dto.Title,
                Message = dto.Message,
                Severity = dto.Severity,
                Status = "Sent",
                Category = dto.Category,
                ActionUrl = dto.ActionUrl,
                CreatedAt = DateTime.UtcNow
            };

            return await _repository.AddAsync(notification);
        }

        public async Task<int> CreateBulkAsync(BulkNotificationDto dto)
        {
            // Validate every recipient exists in M1 before broadcasting.
            // Dedupe first so we don't hit M1 twice for the same user.
            var distinctUserIds = dto.UserIDs.Distinct().ToList();
            foreach (var userId in distinctUserIds)
            {
                await _identityClient.EnsureUserExistsAsync(userId);
            }

            var notifications = distinctUserIds.Select(uid => new Notification
            {
                UserID = uid,
                EntityID = dto.EntityID,
                Title = dto.Title,
                Message = dto.Message,
                Severity = dto.Severity,
                Status = "Sent",
                Category = dto.Category,
                ActionUrl = dto.ActionUrl,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            await _repository.AddRangeAsync(notifications);
            return notifications.Count;
        }

        public async Task MarkReadAsync(int id)
        {
            var n = await _repository.GetByIdAsync(id)
                ?? throw new NotFoundException("NOTIFICATION_NOT_FOUND", "Notification", id);

            if (n.Status == "Read")
                return;   // already read — idempotent

            n.Status = "Read";
            n.ReadAt = DateTime.UtcNow;
            await _repository.UpdateAsync(n);
        }

        public async Task MarkAllReadAsync(int userId)
        {
            var unread = await _repository.GetUnreadByUserAsync(userId);
            var now = DateTime.UtcNow;

            foreach (var n in unread)
            {
                n.Status = "Read";
                n.ReadAt = now;
                await _repository.UpdateAsync(n);
            }
        }

        public async Task DismissAsync(int id)
        {
            var n = await _repository.GetByIdAsync(id)
                ?? throw new NotFoundException("NOTIFICATION_NOT_FOUND", "Notification", id);

            n.Status = "Dismissed";
            n.IsDeleted = true;
            await _repository.UpdateAsync(n);
        }
    }
}
