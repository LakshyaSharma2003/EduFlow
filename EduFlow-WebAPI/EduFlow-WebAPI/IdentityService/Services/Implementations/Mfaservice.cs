using IdentityService.Models;
using IdentityService.Repositories.Interfaces;
using IdentityService.Services.Interfaces;

namespace IdentityService.Services.Implementations
{
    public class MfaService : IMfaService
    {
        // ── Policy constants ──────────────────────────────────────────────────
        private const int OtpValidMinutes = 5;   // code expires after 5 minutes
        private const int ResendCooldownSecs = 60;  // must wait 60 s before resend
        private const int MaxFailedAttempts = 3;   // lockout threshold
        private const int LockoutMinutes = 30;  // lockout duration
        // ─────────────────────────────────────────────────────────────────────

        private readonly IOtpRepository _otpRepo;
        private readonly IAuditLogRepository _auditRepo;
        private readonly ILogger<MfaService> _logger;

        public MfaService(
            IOtpRepository otpRepo,
            IAuditLogRepository auditRepo,
            ILogger<MfaService> logger)
        {
            _otpRepo = otpRepo;
            _auditRepo = auditRepo;
            _logger = logger;
        }

        // =====================================================================
        //  IssueOtpAsync
        //  Called right after password verification for privileged roles.
        //  1. Check for active lockout.
        //  2. Check resend cooldown (1 min).
        //  3. Generate 6-digit OTP, persist, print to console.
        // =====================================================================
        public async Task<(bool Success, string Message)> IssueOtpAsync(int userId, string userName)
        {
            var now = DateTime.UtcNow;

            var existing = await _otpRepo.GetByUserIdAsync(userId);

            // --- Lockout check ---
            if (existing?.LockedUntil != null && existing.LockedUntil > now)
            {
                var remaining = (int)Math.Ceiling((existing.LockedUntil.Value - now).TotalMinutes);
                _logger.LogWarning("OTP issue blocked — user {UserId} locked out for {Min} more min.", userId, remaining);
                return (false, $"Account is locked due to too many failed OTP attempts. " +
                               $"Try again in {remaining} minute(s).");
            }

            // --- Resend cooldown check ---
            if (existing != null && !existing.Used && existing.ResendAllowedAt > now)
            {
                var waitSecs = (int)Math.Ceiling((existing.ResendAllowedAt - now).TotalSeconds);
                _logger.LogInformation("OTP resend cooldown active for user {UserId} — {Sec}s remaining.", userId, waitSecs);
                return (false, $"Please wait {waitSecs} second(s) before requesting a new OTP.");
            }

            // --- Generate and persist ---
            var code = GenerateCode();

            var record = new OtpRecord
            {
                UserID = userId,
                Code = code,
                IssuedAt = now,
                ExpiresAt = now.AddMinutes(OtpValidMinutes),
                ResendAllowedAt = now.AddSeconds(ResendCooldownSecs),
                FailedAttempts = 0,
                LockedUntil = null,
                Used = false
            };

            await _otpRepo.UpsertAsync(record);

            // --- Print to terminal (dev / staging behaviour) ---
            PrintOtpToConsole(userName, code);

            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = userId,
                Action = "MFA_OTP_ISSUED",
                ResourceType = "User",
                ResourceID = userId,
                Details = $"OTP issued for privileged user {userName} (UserID {userId}). " +
                               $"Valid until {record.ExpiresAt:HH:mm:ss} UTC.",
                Timestamp = now
            });

            return (true, "OTP has been generated. Check your terminal / console output.");
        }

        // =====================================================================
        //  VerifyOtpAsync
        //  Called from POST /api/auth/verify-otp.
        //  On success  → marks OTP used, logs MFA_SUCCESS, returns true.
        //  On failure  → increments counter; lockout at MaxFailedAttempts.
        // =====================================================================
        public async Task<(bool Success, string Message)> VerifyOtpAsync(int userId, string code)
        {
            var now = DateTime.UtcNow;

            var record = await _otpRepo.GetByUserIdAsync(userId);

            // No OTP record at all
            if (record == null)
                return (false, "No OTP found. Please log in again to receive a new OTP.");

            // --- Lockout check ---
            if (record.LockedUntil != null && record.LockedUntil > now)
            {
                var remaining = (int)Math.Ceiling((record.LockedUntil.Value - now).TotalMinutes);
                return (false, $"Account is locked. Try again in {remaining} minute(s).");
            }

            // --- Already used ---
            if (record.Used)
                return (false, "OTP has already been used. Please log in again.");

            // --- Expired ---
            if (record.ExpiresAt < now)
            {
                return (false, $"OTP has expired (valid for {OtpValidMinutes} minutes). " +
                               "Please log in again to receive a new OTP.");
            }

            // --- Wrong code ---
            if (record.Code != code.Trim())
            {
                record.FailedAttempts++;

                if (record.FailedAttempts >= MaxFailedAttempts)
                {
                    record.LockedUntil = now.AddMinutes(LockoutMinutes);
                    _logger.LogWarning(
                        "User {UserId} reached {Max} failed OTP attempts — locked for {Min} min.",
                        userId, MaxFailedAttempts, LockoutMinutes);

                    await _otpRepo.SaveChangesAsync();

                    await _auditRepo.AddAsync(new AuditLog
                    {
                        UserID = userId,
                        Action = "MFA_LOCKOUT",
                        ResourceType = "User",
                        ResourceID = userId,
                        Details = $"User locked for {LockoutMinutes} min after " +
                                       $"{MaxFailedAttempts} failed OTP attempts.",
                        Timestamp = now
                    });

                    return (false,
                        $"Too many incorrect attempts. Account locked for {LockoutMinutes} minutes.");
                }

                int attemptsLeft = MaxFailedAttempts - record.FailedAttempts;
                await _otpRepo.SaveChangesAsync();

                _logger.LogWarning(
                    "Wrong OTP for user {UserId}. {Left} attempt(s) remaining.", userId, attemptsLeft);

                return (false, $"Incorrect OTP. {attemptsLeft} attempt(s) remaining.");
            }

            // --- SUCCESS ---
            record.Used = true;
            await _otpRepo.SaveChangesAsync();

            _logger.LogInformation("MFA verified successfully for user {UserId}.", userId);

            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = userId,
                Action = "MFA_OTP_VERIFIED",
                ResourceType = "User",
                ResourceID = userId,
                Details = "OTP verified successfully — full login granted.",
                Timestamp = now
            });

            return (true, "OTP verified successfully.");
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Helpers
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Cryptographically random 6-digit OTP, zero-padded.</summary>
        private static string GenerateCode()
        {
            // Random.Shared.Next is NOT crypto-safe; use RNG for a security-relevant value.
            var bytes = new byte[4];
            System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
            uint value = BitConverter.ToUInt32(bytes, 0) % 1_000_000;
            return value.ToString("D6");   // always 6 digits, e.g. "007341"
        }

        /// <summary>
        /// Prints the OTP to stdout in a clearly visible format.
        /// In production this would be replaced by an email/SMS sender.
        /// </summary>
        private static void PrintOtpToConsole(string userName, string code)
        {
            var border = new string('=', 52);
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine();
            Console.WriteLine(border);
            Console.WriteLine($"  EduFlow MFA — One-Time Password");
            Console.WriteLine(border);
            Console.WriteLine($"  User   : {userName}");
            Console.WriteLine($"  OTP    : {code}");
            Console.WriteLine($"  Valid  : {OtpValidMinutes} minutes from now");
            Console.WriteLine($"  Time   : {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            Console.WriteLine(border);
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}
