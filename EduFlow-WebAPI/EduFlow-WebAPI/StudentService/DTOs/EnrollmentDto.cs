using System.ComponentModel.DataAnnotations;

namespace StudentService.DTOs
{
    // ── EnrollmentDTO ──
    // Returned by GET /api/enrollment and related endpoints.
    // Matches EduFlow.Shared.Contracts.EnrolmentDto (single-L spelling per spec).
    public class EnrollmentDTO
    {
        public int EnrollID { get; set; }
        public int StudentID { get; set; }
        public int CourseID { get; set; }

        // e.g. "Semester 1" through "Semester 8"
        public string Semester { get; set; } = string.Empty;

        // Active | Dropped | Completed
        public string Status { get; set; } = string.Empty;

        public DateTime EnrolledAt { get; set; }

        // Null until GradingService (M6) records a grade
        public int? GradeID { get; set; }

        // Denormalised for convenience — avoids a second round-trip from callers
        public string? StudentName { get; set; }
        public string? StudentRollNumber { get; set; }
    }

    // ── CreateEnrollmentDTO ──
    // POST /api/enrollment — Registrar creates a single enrollment.
    // Service validates StudentID locally and calls CourseClient (M3) to confirm
    // the CourseID exists and is active before writing to DB.
    public class CreateEnrollmentDTO
    {
        [Required]
        public int StudentID { get; set; }

        [Required]
        public int CourseID { get; set; }

        [Required]
        [MaxLength(30)]
        public string Semester { get; set; } = string.Empty;
    }

    // ── BulkEnrollmentDTO ──
    // POST /api/enrollment/bulk — Registrar enrolls multiple students in one call.
    // Each entry is validated individually; partial failures are reported per item.
    public class BulkEnrollmentDTO
    {
        [Required]
        public int CourseID { get; set; }

        [Required]
        [MaxLength(30)]
        public string Semester { get; set; } = string.Empty;

        [Required]
        [MinLength(1)]
        public List<int> StudentIDs { get; set; } = new();
    }

    // ── BulkEnrollmentResultDTO ──
    // Returned from POST /api/enrollment/bulk to report per-student outcomes.
    public class BulkEnrollmentResultDTO
    {
        public int StudentID { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? EnrollID { get; set; }
    }

    // ── DropEnrollmentDTO ──
    // PUT /api/enrollment/{id}/drop — Registrar or Student drops a course.
    public class DropEnrollmentDTO
    {
        // Optional reason for dropping — stored in logs for audit purposes
        [MaxLength(500)]
        public string? Reason { get; set; }
    }

    // ── SetGradeDTO ──
    // PUT /api/enrollment/{id}/grade — Internal endpoint called by GradingService (M6).
    // Auth is via X-API-Key header, not JWT.
    public class SetGradeDTO
    {
        [Required]
        public int GradeID { get; set; }
    }
}
