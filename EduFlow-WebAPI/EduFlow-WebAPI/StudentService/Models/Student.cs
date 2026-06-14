using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentService.Models
{
    public class Student
    {
        [Key]
        public int StudentID { get; set; }

        // FK → IdentityService.User.UserID
        // Every student must already have a User account in M1 (Role = "Student")
        // before M2 creates a Student profile.
        public int UserID { get; set; }

        // Unique roll number assigned by the registrar — e.g. "CS2024001"
        [Required]
        [MaxLength(50)]
        public string RollNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        public DateTime DOB { get; set; }

        // Male | Female | Other
        [Required]
        [MaxLength(20)]
        public string Gender { get; set; } = string.Empty;

        // Stored as JSON: { "email": "...", "phone": "...", "emergency": "..." }
        // Using TEXT so the schema doesn't need to change when fields are added
        [Column(TypeName = "text")]
        public string? ContactInfoJSON { get; set; }

        // Stored as JSON: { "street": "...", "city": "...", "state": "...", "zip": "..." }
        [Column(TypeName = "text")]
        public string? AddressJSON { get; set; }

        // FK → Department.DepartmentID (managed by CurriculumManagement M3)
        public int DepartmentID { get; set; }

        // Batch year range — e.g. AdmissionYear=2022, PassoutYear=2026 → "2022–2026 batch"
        // Used for filtering students by batch during enrollment.
        [Required]
        public int AdmissionYear { get; set; }

        [Required]
        public int PassoutYear { get; set; }

        // Active | Suspended | Graduated
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property — a student can have many enrollments
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}
