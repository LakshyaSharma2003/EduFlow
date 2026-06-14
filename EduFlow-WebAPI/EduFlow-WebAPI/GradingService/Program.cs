using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using GradingService.Clients;
using GradingService.Data;
using GradingService.Repositories.Implementations;
using GradingService.Repositories.Interfaces;
using GradingService.Services.Implementations;
using GradingService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Grading & Transcript Management (M6)
// =============================================================================

// --- 1. Logging (Serilog) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<GradingDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<JwtForwardingHandler>();

// --- 4. DI: Repositories ---
builder.Services.AddScoped<IGradeRepository, GradeRepository>();
builder.Services.AddScoped<ITranscriptRepository, TranscriptRepository>();
builder.Services.AddScoped<IGradeChangeRequestRepository, GradeChangeRequestRepository>();

// --- 5. DI: Services ---
builder.Services.AddScoped<IGradingService, GradingServiceImpl>();
builder.Services.AddScoped<ITranscriptService, TranscriptService>();

// --- 6. HTTP Clients with JWT pass-through ---
//   StudentClient → M2 (StudentService) for enrolment lookups.
//   AcademicClient → M5 (AcademicService) for course metadata on transcripts.
//
//   Both services may be offline in the MVP — clients catch and degrade
//   gracefully rather than hard-failing transcript issuance.

builder.Services.AddHttpClient<StudentClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:StudentService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

builder.Services.AddHttpClient<AcademicClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:CourseCatalogService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// Shared AuditClient — posts audit entries to IdentityService
builder.Services.AddHttpClient<EduFlow.Shared.Audit.AuditClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"]!);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// --- 7. CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

// --- 8. Controllers + Swagger with JWT 'Authorize' button ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Suppress ASP.NET's default ProblemDetails for ModelState errors.
        // Controllers throw ValidationException, ExceptionMiddleware
        // converts to standard EduFlow ApiErrorResponse.
        options.SuppressModelStateInvalidFilter = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Grading & Transcript Management",
        Version = "v1",
        Description = "Records grades, computes GPAs, issues versioned transcripts, " +
                      "and tracks the grade-change approval workflow."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste your JWT token here. Example: eyJhbGci..."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// --- 9. Auto-migrate database on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GradingDbContext>();
    db.Database.Migrate();
}

// --- 10. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();          // 1st — catches everything below
app.UseMiddleware<RequestLoggingMiddleware>();     // 2nd — logs everything below

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors(EduFlowCorsExtensions.PolicyName);

app.UseAuthentication();   // reads JWT → populates HttpContext.User
app.UseAuthorization();    // enforces [Authorize] attributes

app.MapControllers();

app.Run();
