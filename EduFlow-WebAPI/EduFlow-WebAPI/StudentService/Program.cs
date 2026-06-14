using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using StudentService.Clients;
using StudentService.Data;
using StudentService.Repositories.Implementations;
using StudentService.Repositories.Interfaces;
using StudentService.Services.Implementations;
using StudentService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Student Registry & Enrollment (M2)
// =============================================================================
//  Cross-cutting setup (JWT, Serilog, exception middleware) lives in
//  EduFlow.Shared. This file contains only what is unique to M2:
//    - StudentDbContext
//    - DI bindings for M2 repositories, services, and HTTP clients
//    - Named HttpClients to:
//        M1 (IdentityService)    — validate UserID on student creation
//        M3 (CourseCatalogService) — validate CourseID on enrollment
//                                  — validate DepartmentID on student creation
//    - Swagger config with the JWT Authorize button
// =============================================================================

// --- 1. Logging ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<StudentDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<EduFlow.Shared.Auth.JwtForwardingHandler>();

// --- 4. DI: Repositories ---
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();

// --- 5. DI: Services ---
builder.Services.AddScoped<IStudentService, StudentService.Services.Implementations.StudentService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();

// --- 6. Named HttpClients for cross-service calls ---

// Shared AuditClient — posts audit entries to IdentityService
builder.Services.AddHttpClient<EduFlow.Shared.Audit.AuditClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
})
.AddHttpMessageHandler<EduFlow.Shared.Auth.JwtForwardingHandler>();

// M1 — IdentityService: validate UserID + Role when creating a student profile
builder.Services.AddHttpClient<IIdentityClient, IdentityClient>("IdentityService", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// M3 — CourseCatalogService: validate CourseID on enrollment
builder.Services.AddHttpClient<ICourseClient, CourseClient>("CourseCatalogService", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:CourseCatalogService"]
        ?? throw new InvalidOperationException("ServiceUrls:CourseCatalogService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// M3 — CourseCatalogService: validate DepartmentID on student creation / update
builder.Services.AddHttpClient<IDepartmentClient, DepartmentClient>("CourseCatalogServiceDept", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:CourseCatalogService"]
        ?? throw new InvalidOperationException("ServiceUrls:CourseCatalogService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// --- 7. Controllers + Swagger with JWT 'Authorize' button ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

// --- CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Student Registry & Enrollment",
        Version = "v1",
        Description = "Manages student profiles and enrollment.\n" +
                      "→ Calls M1 (IdentityService) to validate UserIDs and roles.\n" +
                      "→ Calls M3 (CourseCatalogService) to validate CourseIDs and DepartmentIDs."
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

// --- 8. Auto-migrate database on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StudentDbContext>();
    db.Database.Migrate();
}

// --- 9. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();          // 1st — catches everything below
app.UseMiddleware<RequestLoggingMiddleware>();     // 2nd — logs everything below

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(EduFlowCorsExtensions.PolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

Log.Information("EduFlow StudentService starting on {Urls}",
    string.Join(", ", app.Urls.DefaultIfEmpty("default ports")));

app.Run();
