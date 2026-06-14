using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GradingService.Models
{
    /// <summary>
    /// A snapshot of a student's grades at the moment of issuance.
    /// Transcripts are versioned and immutable once issued — every re-issue
    /// creates a new row so the audit trail is preserved.
    ///
    /// CoursesJSON contains the full denormalised list of (CourseID, Credits,
    /// GradeLetter, Semester) so the transcript still makes sense even if a
    /// Grade row is later corrected via the grade-change workflow.
    /// </summary>
    public class Transcript
    {
        [Key]
        public int TranscriptID { get; set; }

        [Required]
        public int StudentID { get; set; }

        /// <summary>
        /// JSON array of TranscriptCourseEntryDto. Held as text so the transcript
        /// is a self-contained snapshot independent of live Grade rows.
        /// </summary>
        [Required]
        [Column(TypeName = "nvarchar(max)")]
        public string CoursesJSON { get; set; } = "[]";

        /// <summary>Cumulative GPA at the moment of issuance.</summary>
        [Required]
        [Range(0, 4)]
        public decimal GPA { get; set; }

        public DateTime IssuedAt { get; set; }

        /// <summary>FK to User in IdentityService — Registrar/Admin who issued it.</summary>
        [Required]
        public int IssuedByFK { get; set; }

        /// <summary>Issued | Revoked | Superseded</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Issued";

        /// <summary>
        /// Monotonically incrementing version per StudentID. The first transcript
        /// for a student is version 1, the next is 2, etc. Powers the "transcript
        /// versioning" requirement from the design doc.
        /// </summary>
        [Required]
        public int Version { get; set; } = 1;
    }
}
