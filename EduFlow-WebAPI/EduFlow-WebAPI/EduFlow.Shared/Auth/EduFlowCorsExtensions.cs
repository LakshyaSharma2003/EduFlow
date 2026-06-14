using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EduFlow.Shared.Auth;

/// <summary>
/// One-liner CORS setup that every EduFlow service calls in Program.cs.
///
/// Usage:
/// <code>
/// // In Program.cs:
/// builder.Services.AddEduFlowCors(builder.Configuration);
///
/// // In the pipeline, BEFORE UseAuthentication:
/// app.UseCors(EduFlowCorsExtensions.PolicyName);
/// </code>
///
/// What this does:
///   1. Reads "Cors:AllowedOrigins" from appsettings.json. Falls back to
///      ["http://localhost:4200"] (Angular dev server) when not configured.
///   2. Registers a single named policy ("EduFlowDefault") that allows
///      the configured origins with any method and any header, and supports
///      credentials so JWT cookies/headers pass through.
///   3. AllowCredentials() is incompatible with AllowAnyOrigin(), so we
///      always specify origins explicitly.
///
/// Production notes:
///   - Set Cors:AllowedOrigins to your real frontend URL(s) in
///     appsettings.Production.json (or via env var Cors__AllowedOrigins__0).
///   - Once the Ocelot gateway lands (Phase 3), CORS should move to the
///     gateway only and be removed from individual services.
/// </summary>
public static class EduFlowCorsExtensions
{
    /// <summary>
    /// Name of the CORS policy registered by AddEduFlowCors.
    /// Use this constant in <c>app.UseCors(...)</c> so callers can't typo the policy name.
    /// </summary>
    public const string PolicyName = "EduFlowDefault";

    /// <summary>
    /// Default fallback when Cors:AllowedOrigins isn't configured.
    /// Matches Angular's default dev server port (ng serve).
    /// </summary>
    private static readonly string[] DefaultDevOrigins = { "http://localhost:4200" };

    /// <summary>
    /// Register the EduFlow CORS policy with the DI container.
    /// </summary>
    public static IServiceCollection AddEduFlowCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Read configured origins; fall back to localhost:4200 for dev convenience.
        var configured = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>();

        var origins = (configured != null && configured.Length > 0)
            ? configured
            : DefaultDevOrigins;

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                policy.WithOrigins(origins)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        return services;
    }
}
