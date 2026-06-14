using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Controllers
{
    [ApiController]
    [Route("api/task")]
    [Authorize]
    public class TaskController : ControllerBase
    {
        private readonly ITaskService _service;

        public TaskController(ITaskService service)
        {
            _service = service;
        }

        // =============================================
        //  GET /api/task
        // =============================================
        [HttpGet]
        public async Task<IActionResult> GetMyTasks([FromQuery] bool openOnly = false)
        {
            var userId = User.GetUserId();
            var result = await _service.GetAssignedToUserAsync(userId, includeCompleted: !openOnly);
            return Ok(result);
        }

        // =============================================
        //  GET /api/task/created-by-me
        // =============================================
        [HttpGet("created-by-me")]
        public async Task<IActionResult> GetCreatedByMe()
        {
            var userId = User.GetUserId();
            var result = await _service.GetCreatedByUserAsync(userId);
            return Ok(result);
        }

        // =============================================
        //  GET /api/task/overdue
        // =============================================
        [HttpGet("overdue")]
        public async Task<IActionResult> GetOverdue()
        {
            var userId = User.GetUserId();
            var result = await _service.GetOverdueAsync(userId);
            return Ok(result);
        }

        // =============================================
        //  GET /api/task/all  (Admin only)
        // =============================================
        [HttpGet("all")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> GetAll()
            => Ok(await _service.GetAllAsync());

        // =============================================
        //  GET /api/task/{id}
        // =============================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var task = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("TASK_NOT_FOUND", "Task", id);

            var currentUserId = User.GetUserId();
            var isAdmin = User.IsInRole("Administrator");
            var isInvolved = task.AssignedToUserID == currentUserId
                             || task.CreatedByUserID == currentUserId;

            if (!isInvolved && !isAdmin)
                throw new ForbiddenException("CROSS_USER_ACCESS",
                    "You may only view tasks assigned to or created by you.");

            return Ok(task);
        }

        // =============================================
        //  POST /api/task
        //  Assign a task to one person.
        // =============================================
        [HttpPost]
        [Authorize(Roles = "Administrator,Faculty,Registrar,DepartmentHead")]
        public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED",
                    "One or more fields are invalid.", ToFieldErrors(ModelState));

            var creatorId = User.GetUserId();
            var task = await _service.CreateAsync(dto, creatorId);

            return CreatedAtAction(nameof(GetById), new { id = task.TaskID }, task);
        }

        // =============================================
        //  POST /api/task/bulk
        //  Assign the same task to multiple users at once.
        //  Intended for Faculty assigning to all students
        //  in a course+semester in one request.
        //
        //  Response 200:
        //  {
        //    "createdCount": 23,
        //    "skippedCount": 1,      ← already had this task
        //    "failures": []
        //  }
        // =============================================
        [HttpPost("bulk")]
        [Authorize(Roles = "Administrator,Faculty,Registrar,DepartmentHead")]
        public async Task<IActionResult> CreateBulk([FromBody] BulkCreateTaskDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED",
                    "One or more fields are invalid.", ToFieldErrors(ModelState));

            var creatorId = User.GetUserId();
            var result = await _service.CreateBulkAsync(dto, creatorId);

            return Ok(new
            {
                createdCount = result.CreatedCount,
                skippedCount = result.SkippedCount,
                failures = result.Failures,
                message = $"{result.CreatedCount} task(s) created" +
                               (result.SkippedCount > 0 ? $", {result.SkippedCount} skipped (duplicate)" : "") +
                               (result.Failures.Count > 0 ? $", {result.Failures.Count} failed" : "") + "."
            });
        }

        // =============================================
        //  PATCH /api/task/{id}
        // =============================================
        [HttpPatch("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED",
                    "One or more fields are invalid.", ToFieldErrors(ModelState));

            var task = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("TASK_NOT_FOUND", "Task", id);

            var currentUserId = User.GetUserId();
            var isAdmin = User.IsInRole("Administrator");
            var isAssignee = task.AssignedToUserID == currentUserId;
            var isCreator = task.CreatedByUserID == currentUserId;

            if (!isAssignee && !isCreator && !isAdmin)
                throw new ForbiddenException("CROSS_USER_ACCESS",
                    "You may only update tasks assigned to or created by you.");

            if (isAssignee && !isCreator && !isAdmin)
            {
                if (!string.IsNullOrEmpty(dto.Title)
                    || dto.Description != null
                    || !string.IsNullOrEmpty(dto.Severity)
                    || dto.DueDate.HasValue)
                {
                    throw new ForbiddenException("ASSIGNEE_LIMITED_UPDATE",
                        "As the assignee, you may only update the status field.");
                }
            }

            await _service.UpdateAsync(id, dto);
            return NoContent();
        }

        // =============================================
        //  DELETE /api/task/{id}
        // =============================================
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var task = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("TASK_NOT_FOUND", "Task", id);

            var currentUserId = User.GetUserId();
            var isAdmin = User.IsInRole("Administrator");
            var isCreator = task.CreatedByUserID == currentUserId;

            if (!isCreator && !isAdmin)
                throw new ForbiddenException("CROSS_USER_ACCESS",
                    "Only the task creator or an administrator may delete a task.");

            await _service.DeleteAsync(id);
            return NoContent();
        }

        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
            => modelState
                .Where(kvp => kvp.Value!.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
    }
}
