using GradingService.DTOs;
using GradingService.Models;

namespace GradingService.Services.Interfaces
{
    public interface ITranscriptService
    {
        /// <summary>
        /// Issues a new versioned transcript for a student. Snapshots all
        /// current grades into CoursesJSON. Previous transcripts for this
        /// student are marked Superseded (immutable copies remain).
        /// </summary>
        Task<TranscriptResponseDto> IssueTranscriptAsync(int studentId, int issuedBy);

        Task<TranscriptResponseDto?> GetByIdAsync(int transcriptId);
        Task<TranscriptResponseDto?> GetLatestForStudentAsync(int studentId);
        Task<IEnumerable<TranscriptResponseDto>> GetAllVersionsForStudentAsync(int studentId);

        // Async because it calls _transcripts.UpdateAsync internally.
        Task<Transcript> RevokeAsync(int transcriptId, int revokedBy);
    }
}
