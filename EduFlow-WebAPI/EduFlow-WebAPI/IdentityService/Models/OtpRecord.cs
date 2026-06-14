using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IdentityService.Models
{
    /// <summary>
    /// Stores one active OTP per user.
    /// Only privileged roles (Registrar, Administrator, FinanceOfficer,
    /// ComplianceOfficer, DepartmentHead) get an OTP challenge after password
    /// verification. Non-privileged roles (Student, Faculty) skip MFA entirely.
    ///
    /// One row per user — UPSERTed each time a new OTP is issued.
    /// </summary>
    public class OtpRecord
    {
        [Key]
        public int OtpRecordID { get; set; }

        // One record per user — unique index enforced in AppDbContext
        public int UserID { get; set; }

        [ForeignKey("UserID")]
        public User? User { get; set; }

        // The 6-digit code (stored plain — it is short-lived and valueless after expiry)
        [Required]
        [MaxLength(6)]
        public string Code { get; set; } = string.Empty;

        // UTC time when the code was generated
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        // UTC time after which the code is invalid (IssuedAt + 5 min)
        public DateTime ExpiresAt { get; set; }

        // UTC time before which the user cannot request a NEW code (IssuedAt + 1 min)
        public DateTime ResendAllowedAt { get; set; }

        // Tracks consecutive wrong-OTP entries for the current code
        public int FailedAttempts { get; set; } = 0;

        // When non-null, the user is locked out until this UTC time (30 min penalty)
        public DateTime? LockedUntil { get; set; }

        // True once the code has been successfully verified (prevents replay)
        public bool Used { get; set; } = false;
    }
}
