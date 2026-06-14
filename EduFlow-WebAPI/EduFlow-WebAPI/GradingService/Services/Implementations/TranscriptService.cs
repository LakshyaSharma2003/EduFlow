using System.Text.Json;
using EduFlow.Shared.Errors;
using GradingService.Clients;
using GradingService.DTOs;
using GradingService.Models;
using GradingService.Repositories.Interfaces;
using GradingService.Services.Interfaces;

namespace GradingService.Services.Implementations
{
    /// <summary>
    /// Issues, fetches, and revokes transcripts.
    ///
    /// Transcripts are versioned and immutable: every issuance creates a new
    /// row with Version = previousMax + 1, and any earlier "Issued" transcripts
    /// for that student are flipped to "Superseded". Revocation flips the
    /// status to "Revoked" but never deletes — the audit trail stays intact.
    /// </summary>
    public class TranscriptService : ITranscriptService
    {
        private readonly ITranscriptRepository _transcripts;
        private readonly IGradeRepository _grades;
        private readonly IGradingService _grading;
        private readonly StudentClient _studentClient;
        private readonly AcademicClient _academicClient;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public TranscriptService(
            ITranscriptRepository transcripts,
            IGradeRepository grades,
            IGradingService grading,
            StudentClient studentClient,
            AcademicClient academicClient)
        {
            _transcripts = transcripts;
            _grades = grades;
            _grading = grading;
            _studentClient = studentClient;
            _academicClient = academicClient;
        }

        public async Task<TranscriptResponseDto> IssueTranscriptAsync(int studentId, int issuedBy)
        {
            // 1. Resolve the student's enrolments via M2 (graceful fallback if M2 is offline).
            var enrolments = await _studentClient.GetEnrolmentsForStudentAsync(studentId);

            // If M2 returned nothing (because it's offline or the student has no enrolments
            // in M2), fall back to whatever Grade rows we have. We can't know the
            // (StudentID → EnrollmentID) mapping in that case, so we issue an empty transcript
            // and let the registrar see that something went wrong rather than fail outright.
            var enrollmentIds = enrolments.Select(e => e.EnrollID).ToList();
            var grades = enrollmentIds.Count > 0
                ? _grades.GetByStudentEnrollmentIds(enrollmentIds).ToList()
                : new List<Grade>();

            if (grades.Count == 0)
            {
                throw new ValidationException(
                    "NO_GRADES_TO_ISSUE",
                    $"Cannot issue transcript: student {studentId} has no recorded grades. " +
                    $"Either grades have not been entered, or StudentService is unavailable.");
            }

            // 2. Build the per-course entries with course metadata from M5 (graceful fallback).
            var entries = new List<TranscriptCourseEntryDto>();
            foreach (var grade in grades)
            {
                var enrolment = enrolments.FirstOrDefault(e => e.EnrollID == grade.EnrollmentID);
                var courseId = enrolment?.CourseID ?? 0;

                var courseDto = courseId > 0
                    ? await _academicClient.GetCourseAsync(courseId)
                    : null;

                entries.Add(new TranscriptCourseEntryDto
                {
                    EnrollmentID = grade.EnrollmentID,
                    CourseID = courseId,
                    CourseCode = courseDto?.Code ?? $"C-{courseId}",
                    CourseTitle = courseDto?.Title ?? $"Course {courseId}",
                    Credits = courseDto?.Credits ?? 3,   // placeholder when M5 is offline
                    Semester = grade.Semester,
                    MarksObtained = grade.MarksObtained,
                    GradeLetter = grade.GradeLetter,
                    GradePoints = _grading.LetterToGradePoints(grade.GradeLetter)
                });
            }

            // 3. Compute weighted GPA using REAL credits (not the placeholder in IGradingService).
            var counted = entries.Where(e => e.GradeLetter != "W" && e.GradeLetter != "I").ToList();
            var totalCredits = counted.Sum(e => e.Credits);
            var weighted = counted.Sum(e => e.GradePoints * e.Credits);
            var gpa = totalCredits == 0 ? 0m : Math.Round(weighted / totalCredits, 2);

            // 4. Mark previous Issued transcripts for this student as Superseded.
            var existing = _transcripts.GetByStudentId(studentId);
            foreach (var prev in existing.Where(t => t.Status == "Issued"))
            {
                prev.Status = "Superseded";
                await _transcripts.UpdateAsync(prev);
            }

            // 5. Persist the new versioned transcript.
            var nextVersion = _transcripts.GetMaxVersionForStudent(studentId) + 1;
            var transcript = new Transcript
            {
                StudentID = studentId,
                CoursesJSON = JsonSerializer.Serialize(entries, JsonOpts),
                GPA = gpa,
                IssuedAt = DateTime.UtcNow,
                IssuedByFK = issuedBy,
                Status = "Issued",
                Version = nextVersion
            };
            await _transcripts.AddAsync(transcript);

            return ToDto(transcript, entries);
        }

        public Task<TranscriptResponseDto?> GetByIdAsync(int transcriptId)
        {
            var t = _transcripts.GetById(transcriptId);
            return Task.FromResult(t == null ? null : ToDto(t));
        }

        public Task<TranscriptResponseDto?> GetLatestForStudentAsync(int studentId)
        {
            var t = _transcripts.GetLatestForStudent(studentId);
            return Task.FromResult(t == null ? null : ToDto(t));
        }

        public Task<IEnumerable<TranscriptResponseDto>> GetAllVersionsForStudentAsync(int studentId)
        {
            var results = _transcripts.GetByStudentId(studentId)
                .Select(t => ToDto(t))
                .ToList()
                .AsEnumerable();
            return Task.FromResult(results);
        }

        public async Task<Transcript> RevokeAsync(int transcriptId, int revokedBy)
        {
            var t = _transcripts.GetById(transcriptId)
                ?? throw new NotFoundException("TRANSCRIPT_NOT_FOUND", "Transcript", transcriptId);

            if (t.Status == "Revoked")
            {
                throw new ConflictException(
                    "TRANSCRIPT_ALREADY_REVOKED",
                    $"Transcript {transcriptId} is already revoked.");
            }

            t.Status = "Revoked";
            await _transcripts.UpdateAsync(t);
            return t;
        }

        // =========================================================
        //  Helpers
        // =========================================================

        private static TranscriptResponseDto ToDto(Transcript t, List<TranscriptCourseEntryDto>? entries = null)
        {
            entries ??= JsonSerializer.Deserialize<List<TranscriptCourseEntryDto>>(
                            t.CoursesJSON, JsonOpts)
                        ?? new List<TranscriptCourseEntryDto>();

            return new TranscriptResponseDto
            {
                TranscriptID = t.TranscriptID,
                StudentID = t.StudentID,
                Version = t.Version,
                Status = t.Status,
                GPA = t.GPA,
                IssuedAt = t.IssuedAt,
                IssuedByFK = t.IssuedByFK,
                Courses = entries
            };
        }
    }
}
