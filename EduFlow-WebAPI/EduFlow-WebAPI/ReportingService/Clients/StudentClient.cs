using System.Net.Http.Json;
using EduFlow.Shared.Contracts;

namespace ReportingService.Clients;

/// <summary>
/// Calls M2 StudentService for dashboard data — list of students (for
/// department/status breakdowns) and list of enrolments (for enrolment counts).
///
/// JWT pass-through is automatic via JwtForwardingHandler. The endpoints called
/// here require Registrar/DepartmentHead/Administrator, which is a strict
/// subset of the roles allowed on /api/report/dashboard/enrollment, so any
/// caller authorised to hit the dashboard will also be authorised downstream.
/// </summary>
public class StudentClient
{
    private readonly HttpClient _httpClient;

    public StudentClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// GET /api/student on M2 — returns every student record.
    /// Used by the enrolment dashboard for StudentsByDepartment and
    /// status breakdowns.
    /// </summary>
    public async Task<List<StudentDto>> GetAllStudentsAsync()
    {
        var result = await _httpClient
            .GetFromJsonAsync<List<StudentDto>>("api/student");
        return result ?? new List<StudentDto>();
    }

    /// <summary>
    /// GET /api/enrollment on M2 — returns every enrolment row.
    /// Used by the enrolment dashboard for total/active enrolment counts
    /// and per-semester / per-course breakdowns.
    /// </summary>
    public async Task<List<EnrolmentDto>> GetAllEnrolmentsAsync()
    {
        var result = await _httpClient
            .GetFromJsonAsync<List<EnrolmentDto>>("api/enrollment");
        return result ?? new List<EnrolmentDto>();
    }
}
