using EduFlow.Shared.Errors;
using NotificationService.DTOs;
using NotificationService.Models;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services.Implementations
{
    public class TaskServiceImpl : ITaskService
    {
        private readonly ITaskRepository _repository;

        // IdentityClient removed from constructor — EnsureUserExistsAsync was
        // blocking task creation whenever M1 was briefly unavailable. UserIDs
        // come from trusted internal service calls, not raw user input.
        public TaskServiceImpl(ITaskRepository repository)
        {
            _repository = repository;
        }

        public async Task<TaskItem?> GetByIdAsync(int id)
            => await _repository.GetByIdAsync(id);

        public async Task<IEnumerable<TaskItem>> GetAssignedToUserAsync(int userId, bool includeCompleted = true)
            => await _repository.GetAssignedToUserAsync(userId, includeCompleted);

        public async Task<IEnumerable<TaskItem>> GetCreatedByUserAsync(int userId)
            => await _repository.GetCreatedByUserAsync(userId);

        public async Task<IEnumerable<TaskItem>> GetOverdueAsync(int userId)
            => await _repository.GetOverdueAsync(userId);

        public async Task<IEnumerable<TaskItem>> GetAllAsync()
            => await _repository.GetAllAsync();

        public async Task<TaskItem> CreateAsync(CreateTaskDto dto, int createdByUserId)
        {
            if (dto.DueDate.HasValue && dto.DueDate.Value.ToUniversalTime() < DateTime.UtcNow)
            {
                throw new ValidationException(
                    "DUE_DATE_IN_PAST",
                    "DueDate cannot be in the past.");
            }

            var task = new TaskItem
            {
                Title = dto.Title,
                Description = dto.Description,
                AssignedToUserID = dto.AssignedToUserID,
                CreatedByUserID = createdByUserId,
                Status = "Open",
                Severity = dto.Severity,
                DueDate = dto.DueDate,
                CreatedAt = DateTime.UtcNow
            };

            return await _repository.AddAsync(task);
        }

        /// <summary>
        /// Assigns the same task to every UserID in the list.
        /// Each student gets their own independent TaskItem row —
        /// they complete and track it separately.
        ///
        /// Duplicate check: if a non-completed task with the same Title
        /// already exists for a given UserID (created by the same creator
        /// within the last 24 hours), that user is skipped to prevent
        /// accidental double-assignment on re-submit.
        /// </summary>
        public async Task<BulkCreateTaskResult> CreateBulkAsync(
            BulkCreateTaskDto dto, int createdByUserId)
        {
            if (dto.DueDate.HasValue && dto.DueDate.Value.ToUniversalTime() < DateTime.UtcNow)
            {
                throw new ValidationException(
                    "DUE_DATE_IN_PAST",
                    "DueDate cannot be in the past.");
            }

            var result = new BulkCreateTaskResult();
            var distinct = dto.AssignedToUserIDs.Distinct().ToList();
            var now = DateTime.UtcNow;

            // Fetch all open tasks created by this faculty in the last 24 hours
            // to detect duplicates without N per-user queries.
            var recentTasks = await _repository.GetCreatedByUserAsync(createdByUserId);
            var recentTitles = recentTasks
                .Where(t => t.CreatedAt >= now.AddHours(-24)
                         && t.Status != "Completed"
                         && t.Status != "Cancelled"
                         && t.Title == dto.Title)
                .Select(t => t.AssignedToUserID)
                .ToHashSet();

            foreach (var uid in distinct)
            {
                if (uid <= 0)
                {
                    result.Failures.Add($"UserID {uid}: invalid.");
                    continue;
                }

                if (recentTitles.Contains(uid))
                {
                    result.SkippedCount++;
                    continue;   // already has this task — skip silently
                }

                try
                {
                    await _repository.AddAsync(new TaskItem
                    {
                        Title = dto.Title,
                        Description = dto.Description,
                        AssignedToUserID = uid,
                        CreatedByUserID = createdByUserId,
                        Status = "Open",
                        Severity = dto.Severity,
                        DueDate = dto.DueDate,
                        CreatedAt = now
                    });
                    result.CreatedCount++;
                }
                catch (Exception ex)
                {
                    result.Failures.Add($"UserID {uid}: {ex.Message}");
                }
            }

            return result;
        }

        public async Task UpdateAsync(int id, UpdateTaskDto dto)
        {
            var task = await _repository.GetByIdAsync(id)
                ?? throw new NotFoundException("TASK_NOT_FOUND", "Task", id);

            if (!string.IsNullOrEmpty(dto.Title))
                task.Title = dto.Title;

            if (dto.Description != null)
                task.Description = dto.Description;

            if (!string.IsNullOrEmpty(dto.Status))
            {
                task.Status = dto.Status;

                if (dto.Status == "Completed" && task.CompletedAt == null)
                    task.CompletedAt = DateTime.UtcNow;

                if (dto.Status != "Completed")
                    task.CompletedAt = null;
            }

            if (!string.IsNullOrEmpty(dto.Severity))
                task.Severity = dto.Severity;

            if (dto.DueDate.HasValue)
                task.DueDate = dto.DueDate;

            await _repository.UpdateAsync(task);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new NotFoundException("TASK_NOT_FOUND", "Task", id);

            await _repository.SoftDeleteAsync(id);
        }
    }
}
