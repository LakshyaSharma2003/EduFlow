using System.Net;
using System.Net.Http.Json;
using AttendanceTracking.DTOs;
using EduFlow.Shared.Contracts;
using Serilog;

namespace AttendanceTracking.Clients
{
    /// <summary>
    /// Calls M2 StudentService to validate that a StudentID exists before
    /// recording an attendance row.
    ///
    /// JWT pass-through is automatic via JwtForwardingHandler — the same
    /// Faculty/Admin JWT that authorized the inbound POST /api/attendance
    /// is forwarded to M2.
    ///
    /// Mirrors M4 FinanceService.Clients.StudentClient.
    /// </summary>
    public class StudentClient
    {
        private readonly HttpClient _httpClient;

        public StudentClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Returns true if a Student with the given ID exists in M2.
        /// Returns false on 404. Re-throws on other failures so the caller's
        /// upstream-unavailable middleware kicks in.
        /// </summary>
        public async Task<bool> StudentExistsAsync(int studentId)
        {
            Log.Information("AttendanceTracking → StudentService: verifying StudentID {StudentID}", studentId);

            var response = await _httpClient.GetAsync($"api/student/{studentId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();
            return true;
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

                var student = await response.Content.ReadFromJsonAsync<EduFlow.Shared.Contracts.StudentDto>();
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
