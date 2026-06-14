using System.Net.Http.Json;
using Serilog;

namespace NotificationService.Clients;

/// <summary>
/// Cross-service HTTP client: NotificationService -> StudentService +
/// CourseCatalogService. Uses X-API-Key (no user JWT - background flow).
///
/// Endpoint contracts:
///   POST /api/student/internal/summaries  -> StudentSummary[]
///   POST /api/course/internal/summaries   -> CourseSummary[]
///   GET  /api/enrollment/internal/open-windows -> EnrollmentWindow[]
///
/// Note: course-summaries hits CourseCatalogService, not StudentService.
/// This client uses TWO HttpClients to keep base URLs separate.
/// </summary>
public class StudentClient
{
    private readonly HttpClient _http;            // points to StudentService
    private readonly HttpClient _courseHttp;      // points to CourseCatalogService
    private readonly IConfiguration _config;

    // Named-client injection: Program.cs wires the two underlying HttpClients.
    public StudentClient(IHttpClientFactory factory, IConfiguration config)
    {
        _http = factory.CreateClient("StudentService");
        _courseHttp = factory.CreateClient("CourseCatalogService");
        _config = config;
    }

    private string ApiKey =>
        _config["InternalApi:Key"]
        ?? throw new InvalidOperationException("InternalApi:Key is not configured.");

    // ─── Student summaries (StudentID -> UserID/Name/RollNumber) ──────────
    public async Task<Dictionary<int, StudentSummary>> GetStudentSummariesAsync(
        List<int> studentIds, CancellationToken ct)
    {
        if (studentIds == null || studentIds.Count == 0)
            return new Dictionary<int, StudentSummary>();

        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Post, "api/student/internal/summaries");
            request.Headers.Add("X-API-Key", ApiKey);
            request.Content = JsonContent.Create(new { ids = studentIds });

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning(
                    "StudentClient.summaries returned {Status}", response.StatusCode);
                return new Dictionary<int, StudentSummary>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<StudentSummary>>(cancellationToken: ct);
            return data?.ToDictionary(s => s.StudentID) ?? new Dictionary<int, StudentSummary>();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "StudentClient.summaries failed.");
            return new Dictionary<int, StudentSummary>();
        }
    }

    // ─── Course summaries (CourseID -> Code/Title) ────────────────────────
    public async Task<Dictionary<int, CourseSummary>> GetCourseSummariesAsync(
        List<int> courseIds, CancellationToken ct)
    {
        if (courseIds == null || courseIds.Count == 0)
            return new Dictionary<int, CourseSummary>();

        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Post, "api/course/internal/summaries");
            request.Headers.Add("X-API-Key", ApiKey);
            request.Content = JsonContent.Create(new { ids = courseIds });

            var response = await _courseHttp.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning(
                    "CourseCatalog.summaries returned {Status}", response.StatusCode);
                return new Dictionary<int, CourseSummary>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<CourseSummary>>(cancellationToken: ct);
            return data?.ToDictionary(c => c.CourseID) ?? new Dictionary<int, CourseSummary>();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "CourseCatalog.summaries failed.");
            return new Dictionary<int, CourseSummary>();
        }
    }

    // ─── Enrollment windows ───────────────────────────────────────────────
    public async Task<List<EnrollmentWindow>> GetOpenEnrollmentWindowsAsync(CancellationToken ct)
    {
        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Get, "api/enrollment/internal/open-windows");
            request.Headers.Add("X-API-Key", ApiKey);

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning(
                    "StudentClient.open-windows returned {Status}", response.StatusCode);
                return new List<EnrollmentWindow>();
            }

            var data = await response.Content.ReadFromJsonAsync<List<EnrollmentWindow>>(cancellationToken: ct);
            return data ?? new List<EnrollmentWindow>();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "StudentClient.open-windows failed.");
            return new List<EnrollmentWindow>();
        }
    }
}

public class StudentSummary
{
    public int StudentID { get; set; }
    public int UserID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
}

public class CourseSummary
{
    public int CourseID { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

public class EnrollmentWindow
{
    public int WindowID { get; set; }
    public string Semester { get; set; } = string.Empty;
    public DateTime DeadlineDate { get; set; }
    public List<int> PendingStudentUserIds { get; set; } = new();
}
