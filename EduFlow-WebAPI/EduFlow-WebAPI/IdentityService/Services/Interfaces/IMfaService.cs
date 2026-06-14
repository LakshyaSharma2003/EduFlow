namespace IdentityService.Services.Interfaces
{
    public interface IMfaService
    {
        /// <summary>
        /// Generates a fresh OTP for the user and prints it to the terminal.
        /// Enforces the 1-minute resend cooldown.
        /// Returns (true, "OTP issued.") on success or (false, reason) if cooldown
        /// is still active or the user is locked out.
        /// </summary>
        Task<(bool Success, string Message)> IssueOtpAsync(int userId, string userName);

        /// <summary>
        /// Validates the supplied OTP code.
        /// Handles: expiry, already-used, wrong code (increments failures),
        /// lockout after 3 failures (30-minute block).
        /// Returns (true, "OTP verified.") on success.
        /// </summary>
        Task<(bool Success, string Message)> VerifyOtpAsync(int userId, string code);
    }
}
