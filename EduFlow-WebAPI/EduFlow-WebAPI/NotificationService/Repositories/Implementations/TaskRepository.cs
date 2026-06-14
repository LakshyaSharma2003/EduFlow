using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Models;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories.Implementations
{
    public class TaskRepository : ITaskRepository
    {
        private readonly NotificationDbContext _context;

        public TaskRepository(NotificationDbContext context)
        {
            _context = context;
        }

        public async Task<TaskItem?> GetByIdAsync(int id)
            => await _context.Tasks
                .FirstOrDefaultAsync(t => t.TaskID == id && !t.IsDeleted);

        public async Task<IEnumerable<TaskItem>> GetAssignedToUserAsync(int userId, bool includeCompleted = true)
        {
            var query = _context.Tasks
                .Where(t => t.AssignedToUserID == userId && !t.IsDeleted);

            if (!includeCompleted)
                query = query.Where(t => t.Status != "Completed" && t.Status != "Cancelled");

            return await query
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ThenByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<TaskItem>> GetCreatedByUserAsync(int userId)
            => await _context.Tasks
                .Where(t => t.CreatedByUserID == userId && !t.IsDeleted)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

        public async Task<IEnumerable<TaskItem>> GetOverdueAsync(int userId)
        {
            var now = DateTime.UtcNow;
            return await _context.Tasks
                .Where(t => t.AssignedToUserID == userId
                         && !t.IsDeleted
                         && t.Status != "Completed"
                         && t.Status != "Cancelled"
                         && t.DueDate != null
                         && t.DueDate < now)
                .OrderBy(t => t.DueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<TaskItem>> GetAllAsync()
            => await _context.Tasks
                .Where(t => !t.IsDeleted)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

        public async Task<TaskItem> AddAsync(TaskItem task)
        {
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();
            return task;
        }

        public async Task UpdateAsync(TaskItem task)
        {
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var t = await _context.Tasks.FindAsync(id);
            if (t != null)
            {
                t.IsDeleted = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
            => await _context.Tasks
                .AnyAsync(t => t.TaskID == id && !t.IsDeleted);
    }
}
