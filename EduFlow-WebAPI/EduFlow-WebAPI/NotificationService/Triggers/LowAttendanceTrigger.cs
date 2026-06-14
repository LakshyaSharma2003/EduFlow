using Microsoft.EntityFrameworkCore;
using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;
using Serilog;

namespace NotificationService.BackgroundServices.Triggers;

/// <summary>
/// Fires when a student's attendance percentage in any course drops below
/// the configured threshold (default 75%). Excused absences are excluded
/// from the denominator (matches the B-011 fix on the student-facing UI).
///
/// De-duplication: a student receives at most ONE low-attendance notification
/// per course per 24 hours.
/// </summary>
public class LowAttendanceTrigger : INotificationTrigger
{
    private readonly INotificationService _notifications;
    private readonly NotificationDbContext _db;
    private readonly AttendanceClient _attendanceClient;
    private readonly StudentClient _studentClient;
    private readonly IConfiguration _configuration;

    private int Threshold =>
        _configuration.GetValue<int>("NotificationTriggers:LowAttendance:ThresholdPercent", 75);

    public LowAttendanceTrigger(
        INotificationService notifications,
        NotificationDbContext db,
        AttendanceClient attendanceClient,
        StudentClient studentClient,
        IConfiguration configuration)
    {
        _notifications = notifications;
        _db = db;
        _attendanceClient = attendanceClient;
        _studentClient = studentClient;
        _configuration = configuration;
    }

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var atRisk = await _attendanceClient.GetAtRiskStudentsAsync(Threshold, ct);
        if (atRisk == null || atRisk.Count == 0)
        {
            Log.Debug("LowAttendanceTrigger: no at-risk students.");
            return 0;
        }

        // Resolve StudentID -> (UserID, Name) and CourseID -> (Code, Title)
        var studentIds = atRisk.Select(r => r.StudentID).Distinct().ToList();
        var courseIds = atRisk.Select(r => r.CourseID).Distinct().ToList();

        var studentMap = await _studentClient.GetStudentSummariesAsync(studentIds, ct);
        var courseMap = await _studentClient.GetCourseSummariesAsync(courseIds, ct);

        var since = DateTime.UtcNow.AddHours(-24);
        var created = 0;

        foreach (var r in atRisk)
        {
            if (!studentMap.TryGetValue(r.StudentID, out var student)) continue;
            courseMap.TryGetValue(r.CourseID, out var course);

            var courseCode = course?.Code ?? $"Course #{r.CourseID}";
            var courseTitle = course?.Title ?? string.Empty;

            // De-dupe - skip if we already sent one for this student+course in last 24h
            var alreadySent = await _db.Notifications
                .AnyAsync(n =>
                    n.UserID == student.UserID &&
                    n.EntityID == r.CourseID &&
                    n.Category == "Attendance" &&
                    n.CreatedAt >= since,
                    ct);

            if (alreadySent) continue;

            var severity = r.AttendancePercent < 65 ? "Critical"
                         : r.AttendancePercent < 70 ? "High"
                         : "Medium";

            var titleSuffix = string.IsNullOrEmpty(courseTitle) ? "" : $" - {courseTitle}";

            await _notifications.CreateAsync(new CreateNotificationDto
            {
                UserID = student.UserID,
                EntityID = r.CourseID,
                Title = $"Low attendance in {courseCode}",
                Message = $"Your attendance in {courseCode}{titleSuffix} is " +
                            $"{r.AttendancePercent}%, below the {Threshold}% required " +
                            $"to be eligible for exams. Please contact your faculty.",
                Severity = severity,
                Category = "Attendance",
                ActionUrl = $"/student/attendance?courseId={r.CourseID}"
            });
            created++;
        }

        return created;
    }
}
