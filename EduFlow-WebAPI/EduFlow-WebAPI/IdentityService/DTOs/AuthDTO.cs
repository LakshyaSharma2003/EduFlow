using System.ComponentModel.DataAnnotations;

namespace IdentityService.DTOs
{
    // ── RegisterDTO ──
    // POST /api/auth/register
    public class RegisterDTO
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Phone { get; set; }

        // Student | Faculty | Registrar | DepartmentHead |
        // FinanceOfficer | ComplianceOfficer | Administrator
        public string Role { get; set; } = "Student";
    }

    // ── RegisterAdminDTO ──
    // POST /api/auth/register-admin — bootstrap the first administrator.
    // Caller must supply a matching X-Setup-Key header (configured via Bootstrap:SetupKey).
    // Role is FORCED to "Administrator" server-side — no Role field on this DTO by design,
    // so a request body cannot influence the assigned role.
    public class RegisterAdminDTO
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Phone { get; set; }
    }

    // ── LoginDTO ──
    // POST /api/auth/login
    public class LoginDTO
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    // ── TokenResponseDTO ──
    // Returned after successful register or login
    public class TokenResponseDTO
    {
        public string Token { get; set; } = string.Empty;
        public int UserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// True when a privileged-role login passed credential check but
        /// still needs OTP verification. Token will be empty in this case.
        /// The client should redirect to the OTP entry screen.
        /// </summary>
        public bool MfaPending { get; set; } = false;
    }

    // ── VerifyOtpDTO ──
    // POST /api/auth/verify-otp  (Step 2 for privileged roles)
    public class VerifyOtpDTO
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be exactly 6 digits.")]
        public string Otp { get; set; } = string.Empty;
    }

    // ── ResendOtpDTO ──
    // POST /api/auth/resend-otp  (request a new OTP after the cooldown)
    public class ResendOtpDTO
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    // ── ChangePasswordDTO ──
    // POST /api/auth/change-password (session management feature)
    public class ChangePasswordDTO
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
