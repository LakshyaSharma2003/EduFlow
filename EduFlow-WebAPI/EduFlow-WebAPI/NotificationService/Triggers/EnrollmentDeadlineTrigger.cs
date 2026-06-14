using Microsoft.EntityFrameworkCore;
using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;
using Serilog;

namespace NotificationService.BackgroundServices.Triggers;

/// <summary>
/// Fires reminders before each active enrollment window closes.
///
/// Trigger windows (configurable): 7 / 3 / 1 day(s) before deadline.
/// Severity escalates as the deadline approaches.
///
/// De-duplication: at most ONE notification per student per enrollment
/// window per 24 hours.
/// </summary>
public class EnrollmentDeadlineTrigger : INotificationTrigger
{
    private readonly INotificationService _notifications;
    private readonly NotificationDbContext _db;
    private readonly StudentClient _studentClient;
    private readonly IConfiguration _configuration;

    private int[] ReminderDays =>
        _configuration.GetSection("NotificationTriggers:EnrollmentDeadline:ReminderDays")
            .Get<int[]>() ?? new[] { 7, 3, 1 };

    public EnrollmentDeadlineTrigger(
        INotificationService notifications,
        NotificationDbContext db,
        StudentClient studentClient,
        IConfiguration configuration)
    {
        _notifications = notifications;
        _db = db;
        _studentClient = studentClient;
        _configuration = configuration;
    }

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var openWindows = await _studentClient.GetOpenEnrollmentWindowsAsync(ct);
        if (openWindows == null || openWindows.Count == 0)
        {
            Log.Debug("EnrollmentDeadlineTrigger: no open enrollment windows.");
            return 0;
        }

        var today = DateTime.UtcNow.Date;
        var since = DateTime.UtcNow.AddHours(-24);
        var created = 0;

        foreach (var w in openWindows)
        {
            var daysLeft = (w.DeadlineDate.Date - today).Days;
            if (daysLeft < 0) continue;                       // already closed
            if (!ReminderDays.Contains(daysLeft)) continue;   // not a trigger day

            var severity = daysLeft == 1 ? "Critical"
                         : daysLeft <= 3 ? "High"
                         : "Medium";

            foreach (var studentId in w.PendingStudentUserIds)
            {
                var alreadySent = await _db.Notifications
                    .AnyAsync(n =>
                        n.UserID == studentId &&
                        n.EntityID == w.WindowID &&
                        n.Category == "Enrollment" &&
                        n.CreatedAt >= since,
                        ct);

                if (alreadySent) continue;

                await _notifications.CreateAsync(new CreateNotificationDto
                {
                    UserID = studentId,
                    EntityID = w.WindowID,
                    Title = $"Enrollment closes in {daysLeft} day(s)",
                    Message = $"The enrollment window for {w.Semester} closes on " +
                                $"{w.DeadlineDate:dd MMM yyyy}. Please complete your " +
                                $"course registration before then.",
                    Severity = severity,
                    Category = "Enrollment",
                    ActionUrl = "/student/courses"
                });
                created++;
            }
        }

        return created;
    }
}
