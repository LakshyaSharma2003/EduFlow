using NotificationService.BackgroundServices.Triggers;
using Serilog;

namespace NotificationService.BackgroundServices;

/// <summary>
/// EduFlow background worker — runs every <see cref="Interval"/> minutes,
/// evaluates trigger rules across modules, and fires notifications via the
/// existing NotificationService.
///
/// Triggers currently registered:
///   1. Low-attendance alerts        (Attendance % below threshold)
///   2. Fee due-date reminders       (Invoice due in N days OR overdue)
///   3. Enrollment deadline alerts   (Enrollment window closing soon)
///
/// Each trigger is isolated — a failure in one does not stop the others.
/// Uses IServiceScopeFactory so scoped services (DbContext, repositories,
/// per-trigger HTTP clients) resolve correctly inside the long-running host.
/// </summary>
public class NotificationTriggerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;

    /// <summary>How often the worker runs. Default: 30 minutes.</summary>
    private TimeSpan Interval =>
        TimeSpan.FromMinutes(
            _configuration.GetValue<int>("NotificationTriggers:IntervalMinutes", 30));

    /// <summary>Master kill-switch — defaults to true.</summary>
    private bool Enabled =>
        _configuration.GetValue<bool>("NotificationTriggers:Enabled", true);

    public NotificationTriggerWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Enabled)
        {
            Log.Information("NotificationTriggerWorker is DISABLED via configuration. Exiting.");
            return;
        }

        Log.Information(
            "NotificationTriggerWorker started. Interval: {Interval} minutes.",
            Interval.TotalMinutes);

        // Run once on startup after a short delay so other services finish booting.
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await RunAllTriggersAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Shutting down — normal.
                break;
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "NotificationTriggerWorker tick failed. Will retry on next interval.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));

        Log.Information("NotificationTriggerWorker stopped.");
    }

    private async Task RunAllTriggersAsync(CancellationToken ct)
    {
        var tickStart = DateTime.UtcNow;
        Log.Information("NotificationTriggerWorker tick starting at {Start:O}", tickStart);

        // Each trigger gets its own scope so scoped services (DbContext, etc.)
        // don't bleed state across triggers — and a failure in one does not
        // affect others.
        await RunTriggerSafelyAsync<LowAttendanceTrigger>(
            "LowAttendanceTrigger", ct);

        await RunTriggerSafelyAsync<FeeDueDateTrigger>(
            "FeeDueDateTrigger", ct);

        await RunTriggerSafelyAsync<EnrollmentDeadlineTrigger>(
            "EnrollmentDeadlineTrigger", ct);

        var duration = DateTime.UtcNow - tickStart;
        Log.Information(
            "NotificationTriggerWorker tick completed in {DurationMs} ms.",
            (int)duration.TotalMilliseconds);
    }

    private async Task RunTriggerSafelyAsync<TTrigger>(string name, CancellationToken ct)
        where TTrigger : INotificationTrigger
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var trigger = scope.ServiceProvider.GetRequiredService<TTrigger>();
            var created = await trigger.RunAsync(ct);
            Log.Information(
                "Trigger {Trigger} created {Count} notifications.",
                name, created);
        }
        catch (Exception ex)
        {
            Log.Error(ex,
                "Trigger {Trigger} failed. Other triggers will still run.",
                name);
        }
    }
}
