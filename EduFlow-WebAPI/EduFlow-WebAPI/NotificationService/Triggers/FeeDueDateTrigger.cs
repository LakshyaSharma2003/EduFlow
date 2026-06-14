using Microsoft.EntityFrameworkCore;
using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;
using Serilog;

namespace NotificationService.BackgroundServices.Triggers;

/// <summary>
/// Two-stage alert:
///   1. Reminder - invoice due within "ReminderDays" days (default 7, then 3, then 1)
///   2. Overdue  - invoice past due
///
/// De-duplication: at most ONE notification per invoice per 24 hours.
/// </summary>
public class FeeDueDateTrigger : INotificationTrigger
{
    private readonly INotificationService _notifications;
    private readonly NotificationDbContext _db;
    private readonly FinanceClient _financeClient;
    private readonly StudentClient _studentClient;
    private readonly IConfiguration _configuration;

    private int[] ReminderDays =>
        _configuration.GetSection("NotificationTriggers:FeeDueDate:ReminderDays")
            .Get<int[]>() ?? new[] { 7, 3, 1 };

    public FeeDueDateTrigger(
        INotificationService notifications,
        NotificationDbContext db,
        FinanceClient financeClient,
        StudentClient studentClient,
        IConfiguration configuration)
    {
        _notifications = notifications;
        _db = db;
        _financeClient = financeClient;
        _studentClient = studentClient;
        _configuration = configuration;
    }

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var invoices = await _financeClient.GetUnpaidInvoicesAsync(ct);
        if (invoices == null || invoices.Count == 0)
        {
            Log.Debug("FeeDueDateTrigger: no unpaid invoices.");
            return 0;
        }

        // Resolve StudentID -> UserID for all candidate invoices in one call.
        var studentIds = invoices.Select(i => i.StudentID).Distinct().ToList();
        var studentMap = await _studentClient.GetStudentSummariesAsync(studentIds, ct);

        var today = DateTime.UtcNow.Date;
        var since = DateTime.UtcNow.AddHours(-24);
        var created = 0;

        foreach (var inv in invoices)
        {
            if (!studentMap.TryGetValue(inv.StudentID, out var student)) continue;

            var daysUntilDue = (inv.DueDate.Date - today).Days;

            string? title = null, message = null, severity = null;

            if (daysUntilDue < 0)
            {
                var daysOverdue = -daysUntilDue;
                title = $"Invoice #{inv.InvoiceID} is OVERDUE";
                message = $"Your invoice of {inv.Currency} {inv.Amount:N2} was due on " +
                           $"{inv.DueDate:dd MMM yyyy} ({daysOverdue} day(s) ago). " +
                           $"Please make the payment immediately to avoid penalties.";
                severity = daysOverdue >= 7 ? "Critical" : "High";
            }
            else if (ReminderDays.Contains(daysUntilDue))
            {
                title = $"Invoice #{inv.InvoiceID} due in {daysUntilDue} day(s)";
                message = $"Your invoice of {inv.Currency} {inv.Amount:N2} is due on " +
                           $"{inv.DueDate:dd MMM yyyy}. Please make the payment on time.";
                severity = daysUntilDue == 1 ? "High" : "Medium";
            }

            if (title == null) continue;

            // De-dupe - already sent today?
            var alreadySent = await _db.Notifications
                .AnyAsync(n =>
                    n.UserID == student.UserID &&
                    n.EntityID == inv.InvoiceID &&
                    n.Category == "Finance" &&
                    n.CreatedAt >= since,
                    ct);

            if (alreadySent) continue;

            await _notifications.CreateAsync(new CreateNotificationDto
            {
                UserID = student.UserID,
                EntityID = inv.InvoiceID,
                Title = title!,
                Message = message!,
                Severity = severity!,
                Category = "Finance",
                ActionUrl = $"/student/finance?invoiceId={inv.InvoiceID}"
            });
            created++;
        }

        return created;
    }
}
