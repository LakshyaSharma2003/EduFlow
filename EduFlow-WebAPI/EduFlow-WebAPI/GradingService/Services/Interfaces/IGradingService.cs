using EduFlow.Shared.Contracts;
using GradingService.DTOs;
using GradingService.Models;

namespace GradingService.Services.Interfaces
{
    public interface IGradingService
    {
        // ----- Grade entry -----
        Task<GradeDto> RecordGradeAsync(CreateGradeDto dto, int recordedBy);

        /// <summary>
        /// Bulk-records grades after pre-validating every distinct EnrollmentID
        /// against M2 once (not per row). Returns a summary of inserted /
        /// skipped / failed rows so the CSV importer can show the caller which
        /// rows didn't land and why.
        /// </summary>
        Task<BulkGradeResult> RecordBulkGradesAsync(List<CreateGradeDto> records, int recordedBy);

        // ----- Reads -----
        Grade? GetGrade(int gradeId);
        Grade? GetGradeByEnrollment(int enrollmentId);
        IEnumerable<Grade> GetGradesBySemester(string semester);

        // ----- GPA -----
        Task<StudentGpaSummaryDto> ComputeGpaForStudentAsync(int studentId, IEnumerable<int> enrollmentIds);
        decimal LetterToGradePoints(string gradeLetter);
        string MarksToLetter(decimal marks);

        // ----- Grade-change workflow -----
        // Async because the repositories they call now use SaveChangesAsync.
        Task<GradeChangeRequest> SubmitChangeRequestAsync(CreateGradeChangeRequestDto dto, int requestedBy);
        Task<GradeChangeRequest> DecideChangeRequestAsync(int requestId, GradeChangeDecisionDto decision, int decidedBy);
        IEnumerable<GradeChangeRequest> GetPendingChangeRequests();
        IEnumerable<GradeChangeRequest> GetAllChangeRequests();
        IEnumerable<GradeChangeRequest> GetChangeRequestsForGrade(int gradeId);

        // ----- Aggregated summary for ReportingService -----
        IEnumerable<GradeBucketSummaryDto> GetGradeSummary();
    }

    /// <summary>Outcome of a bulk insert — successes and per-row failures.</summary>
    public class BulkGradeResult
    {
        public int InsertedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<string> Failures { get; set; } = new();
    }
}
