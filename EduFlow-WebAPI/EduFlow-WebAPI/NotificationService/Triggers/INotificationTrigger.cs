namespace NotificationService.BackgroundServices.Triggers;

/// <summary>
/// Common contract for every notification trigger.
/// Each implementation is responsible for:
///   1. Querying its source-of-truth service for trigger conditions
///   2. De-duplicating (don't spam the same student daily)
///   3. Creating notifications via INotificationService
///   4. Returning the number of notifications it actually created
/// </summary>
public interface INotificationTrigger
{
    Task<int> RunAsync(CancellationToken ct);
}
