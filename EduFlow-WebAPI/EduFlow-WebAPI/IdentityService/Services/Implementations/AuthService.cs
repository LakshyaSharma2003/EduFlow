using IdentityService.DTOs;
using IdentityService.Helpers;
using IdentityService.Models;
using IdentityService.Repositories.Interfaces;
using IdentityService.Services.Interfaces;

namespace IdentityService.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepo;
        private readonly IAuditLogRepository _auditRepo;
        private readonly IMfaService _mfaService;
        private readonly JwtHelper _jwtHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<AuthService> _logger;

        // Roles allowed via open self-registration
        private static readonly string[] AllowedRoles =
        {
            "Student", "Faculty", "Registrar",
            "DepartmentHead", "FinanceOfficer",
            "ComplianceOfficer"
        };

        // These roles get an OTP challenge after password verification
        private static readonly HashSet<string> PrivilegedRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "Registrar", "Administrator", "FinanceOfficer",
            "ComplianceOfficer", "DepartmentHead"
        };

        public AuthService(
            IUserRepository userRepo,
            IAuditLogRepository auditRepo,
            IMfaService mfaService,
            JwtHelper jwtHelper,
            IConfiguration config,
            ILogger<AuthService> logger)
        {
            _userRepo = userRepo;
            _auditRepo = auditRepo;
            _mfaService = mfaService;
            _jwtHelper = jwtHelper;
            _config = config;
            _logger = logger;
        }

        public async Task<(bool Success, string Message, TokenResponseDTO? Data)> RegisterAsync(RegisterDTO dto)
        {
            // Validate role against the EduFlow role list from the requirement
            if (!AllowedRoles.Contains(dto.Role))
                return (false, $"Role must be one of: {string.Join(", ", AllowedRoles)}", null);

            // Check email uniqueness
            if (await _userRepo.EmailExistsAsync(dto.Email))
            {
                _logger.LogWarning("Register attempt with existing email: {Email}", dto.Email);
                return (false, "Email is already registered.", null);
            }

            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                Phone = dto.Phone,
                Role = dto.Role,
                Status = "Active",
                // BCrypt.HashPassword handles salting automatically
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _userRepo.CreateAsync(user);

            _logger.LogInformation("User registered: {Email} [{Role}]", dto.Email, dto.Role);

            // Write audit log for this registration
            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = user.UserID,
                Action = "REGISTER",
                ResourceType = "User",
                ResourceID = user.UserID,
                Details = $"New user registered: {user.Name} with role {user.Role}",
                Timestamp = DateTime.UtcNow
            });

            // No token is issued on registration — the caller must POST /auth/login next.
            // Token and ExpiresAt are left at their zero-value defaults intentionally.
            return (true, "Registration successful. Please log in to obtain a token.", new TokenResponseDTO
            {
                UserID = user.UserID,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role
            });
        }

        // =====================================================================
        //  RegisterAdminAsync — bootstrap path for the FIRST administrator.
        //
        //  SECURITY:
        //   - Returns BOOTSTRAP_DISABLED when Bootstrap:SetupKey is empty/missing.
        //     This is the production posture — the endpoint is dead by default.
        //   - Returns INVALID_SETUP_KEY when the header doesn't match.
        //   - Role is FORCED to "Administrator" — caller cannot influence it.
        //   - Setup key comparison is timing-safe (FixedTimeEquals).
        //   - Audit log uses a distinct action "REGISTER_ADMIN_BOOTSTRAP" so this
        //     event is easy to grep for in incident reviews.
        //   - TODO: add rate limiting at the gateway in Phase 3 (e.g., 3 attempts / hour / IP).
        // =====================================================================
        public async Task<(bool Success, string Message, TokenResponseDTO? Data)> RegisterAdminAsync(
            RegisterAdminDTO dto, string? providedSetupKey)
        {
            var configuredKey = _config["Bootstrap:SetupKey"];

            // Endpoint disabled when no key is configured.
            if (string.IsNullOrWhiteSpace(configuredKey))
            {
                _logger.LogWarning("RegisterAdmin called but Bootstrap:SetupKey is not configured. Refusing.");
                return (false, "Admin bootstrap is disabled.", null);
            }

            // Timing-safe comparison so attackers can't measure response time to guess the key.
            if (string.IsNullOrEmpty(providedSetupKey) || !FixedTimeEquals(providedSetupKey, configuredKey))
            {
                _logger.LogWarning("RegisterAdmin called with invalid setup key from email {Email}.", dto.Email);
                return (false, "Invalid setup key.", null);
            }

            // Email uniqueness — same as RegisterAsync.
            if (await _userRepo.EmailExistsAsync(dto.Email))
            {
                _logger.LogWarning("RegisterAdmin attempt with existing email: {Email}", dto.Email);
                return (false, "Email is already registered.", null);
            }

            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                Phone = dto.Phone,
                Role = "Administrator",          // forced — never read from request body
                Status = "Active",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _userRepo.CreateAsync(user);

            _logger.LogWarning(
                "ADMIN BOOTSTRAP: new Administrator created via /register-admin: {Email} (UserID {UserID}).",
                user.Email, user.UserID);

            // Distinct audit action so this event stands out in audit log queries.
            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = user.UserID,
                Action = "REGISTER_ADMIN_BOOTSTRAP",
                ResourceType = "User",
                ResourceID = user.UserID,
                Details = $"Administrator bootstrapped via /register-admin: {user.Name} ({user.Email})",
                Timestamp = DateTime.UtcNow
            });

            // No token is issued on admin bootstrap — the caller must POST /auth/login next.
            // Token and ExpiresAt are left at their zero-value defaults intentionally.
            return (true, "Administrator registration successful. Please log in to obtain a token.", new TokenResponseDTO
            {
                UserID = user.UserID,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role
            });
        }

        // Constant-time string comparison to prevent timing side-channel attacks
        // when validating the setup key.
        private static bool FixedTimeEquals(string a, string b)
        {
            var aBytes = System.Text.Encoding.UTF8.GetBytes(a);
            var bBytes = System.Text.Encoding.UTF8.GetBytes(b);
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
        }

        public async Task<(bool Success, string Message, TokenResponseDTO? Data)> LoginAsync(LoginDTO dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);

            if (user == null)
            {
                _logger.LogWarning("Login failed — unknown email: {Email}", dto.Email);
                return (false, "Invalid email or password.", null);
            }

            if (user.Status == "Suspended")
            {
                _logger.LogWarning("Suspended user login attempt: {Email}", dto.Email);
                return (false, "Your account has been suspended. Contact the administrator.", null);
            }

            if (user.Status == "Inactive")
                return (false, "Your account is inactive. Contact the administrator.", null);

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                _logger.LogWarning("Invalid password for: {Email}", dto.Email);
                return (false, "Invalid email or password.", null);
            }

            // ── MFA fork ─────────────────────────────────────────────────────
            if (PrivilegedRoles.Contains(user.Role))
            {
                var (otpIssued, otpMsg) = await _mfaService.IssueOtpAsync(user.UserID, user.Name);
                if (!otpIssued)
                    return (false, otpMsg, null);

                _logger.LogInformation(
                    "MFA OTP issued for privileged user {Email} [{Role}].", user.Email, user.Role);

                await _auditRepo.AddAsync(new AuditLog
                {
                    UserID = user.UserID,
                    Action = "LOGIN_MFA_PENDING",
                    ResourceType = "User",
                    ResourceID = user.UserID,
                    Details = $"Credentials verified for {user.Name} ({user.Role}). Awaiting OTP.",
                    Timestamp = DateTime.UtcNow
                });

                // Return partial response — NO token until OTP is verified
                return (true, otpMsg, new TokenResponseDTO
                {
                    Token = string.Empty,
                    UserID = user.UserID,
                    Name = user.Name,
                    Email = user.Email,
                    Role = user.Role,
                    MfaPending = true,
                    ExpiresAt = DateTime.UtcNow
                });
            }
            // ─────────────────────────────────────────────────────────────────

            // Non-privileged (Student / Faculty) — issue JWT directly
            _logger.LogInformation("User logged in: {Email} [{Role}]", user.Email, user.Role);

            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = user.UserID,
                Action = "LOGIN",
                ResourceType = "User",
                ResourceID = user.UserID,
                Details = $"User {user.Name} logged in successfully (no MFA required).",
                Timestamp = DateTime.UtcNow
            });

            var token = _jwtHelper.GenerateToken(user);

            return (true, "Login successful.", new TokenResponseDTO
            {
                Token = token,
                UserID = user.UserID,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                MfaPending = false,
                ExpiresAt = _jwtHelper.GetExpiry()
            });
        }

        // =====================================================================
        //  VerifyOtpAsync — Step 2 for privileged roles
        // =====================================================================
        public async Task<(bool Success, string Message, TokenResponseDTO? Data)> VerifyOtpAsync(
            VerifyOtpDTO dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);
            if (user == null)
                return (false, "User not found.", null);

            var (verified, msg) = await _mfaService.VerifyOtpAsync(user.UserID, dto.Otp);
            if (!verified)
                return (false, msg, null);

            _logger.LogInformation(
                "Privileged user {Email} [{Role}] completed MFA — JWT issued.", user.Email, user.Role);

            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = user.UserID,
                Action = "LOGIN",
                ResourceType = "User",
                ResourceID = user.UserID,
                Details = $"User {user.Name} ({user.Role}) completed MFA and logged in.",
                Timestamp = DateTime.UtcNow
            });

            var token = _jwtHelper.GenerateToken(user);

            return (true, "Login successful.", new TokenResponseDTO
            {
                Token = token,
                UserID = user.UserID,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                MfaPending = false,
                ExpiresAt = _jwtHelper.GetExpiry()
            });
        }

        // =====================================================================
        //  ResendOtpAsync — request a fresh OTP (1-minute cooldown enforced in MfaService)
        // =====================================================================
        public async Task<(bool Success, string Message)> ResendOtpAsync(ResendOtpDTO dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);
            if (user == null)
                return (false, "User not found.");

            if (!PrivilegedRoles.Contains(user.Role))
                return (false, "MFA is not required for this account.");

            return await _mfaService.IssueOtpAsync(user.UserID, user.Name);
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int userID, ChangePasswordDTO dto)
        {
            var user = await _userRepo.GetByIdAsync(userID);
            if (user == null) return (false, "User not found.");

            // Verify current password before allowing change
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
                return (false, "Current password is incorrect.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepo.UpdateAsync(user);

            _logger.LogInformation("Password changed for UserID: {UserID}", userID);

            await _auditRepo.AddAsync(new AuditLog
            {
                UserID = userID,
                Action = "PASSWORD_CHANGE",
                ResourceType = "User",
                ResourceID = userID,
                Details = "User changed their password",
                Timestamp = DateTime.UtcNow
            });

            return (true, "Password changed successfully.");
        }
    }
}
