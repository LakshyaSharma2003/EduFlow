using IdentityService.DTOs;

namespace IdentityService.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message, TokenResponseDTO? Data)> RegisterAsync(RegisterDTO dto);
        Task<(bool Success, string Message, TokenResponseDTO? Data)> RegisterAdminAsync(RegisterAdminDTO dto, string? providedSetupKey);

        /// <summary>
        /// Step 1 of login for ALL users.
        /// - Non-privileged roles (Student, Faculty): returns JWT immediately (MFA not required).
        /// - Privileged roles: validates credentials, issues OTP to terminal, returns
        ///   MfaPending=true with NO token. Caller must POST /api/auth/verify-otp next.
        /// </summary>
        Task<(bool Success, string Message, TokenResponseDTO? Data)> LoginAsync(LoginDTO dto);

        /// <summary>
        /// Step 2 of login — privileged roles only.
        /// Validates the OTP; on success returns a full JWT.
        /// </summary>
        Task<(bool Success, string Message, TokenResponseDTO? Data)> VerifyOtpAsync(VerifyOtpDTO dto);

        /// <summary>
        /// Re-sends (or issues a fresh) OTP for a pending MFA session.
        /// Enforces the 1-minute resend cooldown.
        /// </summary>
        Task<(bool Success, string Message)> ResendOtpAsync(ResendOtpDTO dto);

        Task<(bool Success, string Message)> ChangePasswordAsync(int userID, ChangePasswordDTO dto);
    }
}
