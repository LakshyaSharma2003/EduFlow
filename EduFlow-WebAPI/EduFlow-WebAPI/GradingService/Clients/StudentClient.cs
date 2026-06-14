using System.Net.Http.Json;
using EduFlow.Shared.Contracts;
using Serilog;

namespace GradingService.Clients
{
    /// <summary>
    /// Calls M2 StudentService to validate enrolments and resolve a student's
    /// list of (StudentID → enrolments) for transcript generation.
    ///
    /// JWT pass-through is automatic via JwtForwardingHandler.
    ///
    /// Note: M2 (StudentService) is not yet built in the MVP. Until it ships,
    /// transcript issuance falls back to whatever EnrollmentIDs already have
    /// Grade rows in this service's own DB, with the StudentID supplied by
    /// the caller. See TranscriptService.IssueTranscript for the fallback path.
    /// </summary>
    public class StudentClient
    {
        private readonly HttpClient _httpClient;

        public StudentClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Returns all enrolments for a single student. Used when we need to
        /// know which EnrollmentIDs belong to a student so we can grab their
        /// grades from our own DB.
        /// </summary>
        public async Task<List<EnrolmentDto>> GetEnrolmentsForStudentAsync(int studentId)
        {
            try
            {
                Log.Information("Calling StudentService for enrolments of StudentID {StudentID}", studentId);

                var result = await _httpClient
                    .GetFromJsonAsync<List<EnrolmentDto>>(
                        $"api/enrollment/student/{studentId}");

                return result ?? new List<EnrolmentDto>();
            }
            catch (Exception ex)
            {
                Log.Warning(ex,
                    "StudentService unavailable while fetching enrolments for {StudentID} — degrading gracefully",
                    studentId);
                return new List<EnrolmentDto>();
            }
        }

        /// <summary>
        /// Validates that an EnrollmentID exists. Returns null if M2 is offline
        /// or the enrolment doesn't exist — caller decides whether to hard-fail.
        /// </summary>
        public async Task<EnrolmentDto?> GetEnrolmentAsync(int enrollmentId)
        {
            try
            {
                Log.Information("Validating EnrollmentID {EnrollmentID} via StudentService", enrollmentId);

                return await _httpClient
                    .GetFromJsonAsync<EnrolmentDto>($"api/enrollment/{enrollmentId}");
            }
            catch (HttpRequestException ex)
            {
                Log.Warning(ex,
                    "Could not reach StudentService to validate enrolment {EnrollmentID}",
                    enrollmentId);
                return null;
            }
        }

        /// <summary>
        /// Calls GET /api/student/me on M2 with the user's JWT pass-through.
        /// Returns the StudentID of the authenticated student, or null if
        /// the JWT is not a Student, no student profile is linked, or M2 is down.
        ///
        /// Used by auth-by-self checks: controllers compare the returned
        /// StudentID with the resource's owner StudentID to decide whether a
        /// non-privileged caller may read this resource.
        /// </summary>
        public async Task<int?> GetMyStudentIdAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/student/me");
                if (!response.IsSuccessStatusCode)
                {
                    Log.Warning(
                        "StudentService /me returned {StatusCode} — auth-by-self check will fail closed",
                        (int)response.StatusCode);
                    return null;
                }

                var student = await response.Content.ReadFromJsonAsync<StudentDto>();
                return student?.StudentID;
            }
            catch (Exception ex)
            {
                Log.Warning(ex,
                    "StudentService /me call failed — auth-by-self check will fail closed");
                return null;
            }
        }
    }
}
