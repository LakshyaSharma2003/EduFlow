using System.ComponentModel.DataAnnotations;

namespace StudentService.DTOs
{
    // ── StudentDTO ──
    // Returned by GET /api/student and GET /api/student/{id}
    // Matches EduFlow.Shared.Contracts.StudentDto exactly so other services
    // (M4, M6, M7, M8) can deserialize responses into the shared contract type.
    public class StudentDTO
    {
        public int StudentID { get; set; }
        public int UserID { get; set; }
        public string RollNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateTime DOB { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string? ContactInfoJSON { get; set; }
        public string? AddressJSON { get; set; }
        public int DepartmentID { get; set; }

        // Batch year — e.g. 2022–2026
        public int AdmissionYear { get; set; }
        public int PassoutYear { get; set; }

        // Active | Suspended | Graduated
        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }

    // ── CreateStudentDTO ──
    // POST /api/student — Registrar/Administrator creates a new student profile.
    // Requires a valid UserID from M1 — the caller must first register a User
    // with Role="Student" in IdentityService before calling this endpoint.
    public class CreateStudentDTO
    {
        [Required]
        public int UserID { get; set; }

        [Required]
        [MaxLength(50)]
        public string RollNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateTime DOB { get; set; }

        // Male | Female | Other
        [Required]
        [MaxLength(20)]
        public string Gender { get; set; } = string.Empty;

        public string? ContactInfoJSON { get; set; }

        public string? AddressJSON { get; set; }

        [Required]
        public int DepartmentID { get; set; }

        // Batch year — e.g. AdmissionYear=2022, PassoutYear=2026
        [Required]
        [Range(2000, 2100, ErrorMessage = "AdmissionYear must be a valid year.")]
        public int AdmissionYear { get; set; }

        [Required]
        [Range(2000, 2100, ErrorMessage = "PassoutYear must be a valid year.")]
        public int PassoutYear { get; set; }
    }

    // ── UpdateStudentDTO ──
    // PUT /api/student/{id} — only mutable fields.
    // UserID, RollNumber, and CreatedAt are server-managed and cannot be changed.
    public class UpdateStudentDTO
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateTime DOB { get; set; }

        [Required]
        [MaxLength(20)]
        public string Gender { get; set; } = string.Empty;

        public string? ContactInfoJSON { get; set; }

        public string? AddressJSON { get; set; }

        [Required]
        public int DepartmentID { get; set; }

        // Batch year — e.g. AdmissionYear=2022, PassoutYear=2026
        [Required]
        [Range(2000, 2100, ErrorMessage = "AdmissionYear must be a valid year.")]
        public int AdmissionYear { get; set; }

        [Required]
        [Range(2000, 2100, ErrorMessage = "PassoutYear must be a valid year.")]
        public int PassoutYear { get; set; }

        // Active | Suspended | Graduated — Registrar/Admin only
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;
    }
}
