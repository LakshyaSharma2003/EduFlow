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
    [Route("api/notification")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _service;

        public NotificationController(INotificationService service)
        {
            _service = service;
        }

        // =============================================
        //  GET /api/notification
        //  Returns the current user's notifications.
        //  Recipient is the JWT user — never trust query params.
        // =============================================
        [HttpGet]
        public async Task<IActionResult> GetMyNotifications([FromQuery] bool unreadOnly = false)
        {
            var userId = User.GetUserId();
            var result = unreadOnly
                ? await _service.GetUnreadForUserAsync(userId)
                : await _service.GetForUserAsync(userId);
            return Ok(result);
        }

        // =============================================
        //  GET /api/notification/unread/count
        //  Just the unread count — for badge display.
        // =============================================
        [HttpGet("unread/count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = User.GetUserId();
            var count = await _service.GetUnreadCountAsync(userId);
            return Ok(new { count });
        }

        // =============================================
        //  GET /api/notification/{id}
        //  Read a single notification — must be owner or admin.
        // =============================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var notification = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("NOTIFICATION_NOT_FOUND", "Notification", id);

            var currentUserId = User.GetUserId();
            var isPrivileged = User.IsInRole("Administrator");

            if (notification.UserID != currentUserId && !isPrivileged)
            {
                throw new ForbiddenException(
                    "CROSS_USER_ACCESS",
                    "You may only view your own notifications.");
            }

            return Ok(notification);
        }

        // =============================================
        //  POST /api/notification
        //  Create a notification for ONE user.
        //  Restricted — only privileged roles can send notifications.
        // =============================================
        [HttpPost]
        [Authorize(Roles = "Administrator,Faculty,Registrar,ComplianceOfficer,DepartmentHead,FinanceOfficer, Student")]
        public async Task<IActionResult> Create([FromBody] CreateNotificationDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var notification = await _service.CreateAsync(dto);
            return CreatedAtAction(
                nameof(GetById),
                new { id = notification.NotificationID },
                notification);
        }

        // =============================================
        //  POST /api/notification/bulk
        //  Send the same notification to many users — for announcements.
        // =============================================
        [HttpPost("bulk")]
        [Authorize(Roles = "Administrator,Registrar")]
        public async Task<IActionResult> CreateBulk([FromBody] BulkNotificationDto dto)
        {
            if (!ModelState.IsValid)
            {
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more fields are invalid.",
                    ToFieldErrors(ModelState));
            }

            var count = await _service.CreateBulkAsync(dto);
            return Ok(new { sent = count, message = $"{count} notifications dispatched." });
        }

        // =============================================
        //  PATCH /api/notification/{id}/read
        //  Mark a single notification as read. Owner or admin only.
        // =============================================
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var notification = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("NOTIFICATION_NOT_FOUND", "Notification", id);

            var currentUserId = User.GetUserId();
            if (notification.UserID != currentUserId && !User.IsInRole("Administrator"))
            {
                throw new ForbiddenException(
                    "CROSS_USER_ACCESS",
                    "You may only mark your own notifications as read.");
            }

            await _service.MarkReadAsync(id);
            return NoContent();
        }

        // =============================================
        //  POST /api/notification/read-all
        //  Mark all current user's unread notifications as read.
        // =============================================
        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = User.GetUserId();
            await _service.MarkAllReadAsync(userId);
            return NoContent();
        }

        // =============================================
        //  DELETE /api/notification/{id}
        //  Soft-delete (dismiss) a notification.
        // =============================================
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Dismiss(int id)
        {
            var notification = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("NOTIFICATION_NOT_FOUND", "Notification", id);

            var currentUserId = User.GetUserId();
            if (notification.UserID != currentUserId && !User.IsInRole("Administrator"))
            {
                throw new ForbiddenException(
                    "CROSS_USER_ACCESS",
                    "You may only dismiss your own notifications.");
            }

            await _service.DismissAsync(id);
            return NoContent();
        }

        // ----- helpers -----
        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
        {
            return modelState
                .Where(kvp => kvp.Value!.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
        }
    }
}
