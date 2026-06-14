using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using TimetableSchedulingService.Clients;
using TimetableSchedulingService.Data;
using TimetableSchedulingService.Repositories;
using TimetableSchedulingService.Services;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Timetable & Scheduling
// =============================================================================
//  Cross-cutting setup (JWT, Serilog, exception middleware, CORS) lives in
//  EduFlow.Shared. This file only contains what is unique to this service:
//    - AppDbContext (Timetable DB)
//    - DI bindings for repositories, services, and HTTP clients
//    - Named HttpClients to:
//        IdentityService      — validate FacultyID + role on timetable writes
//        CourseCatalogService — validate CourseID is Active on timetable writes
//    - Swagger config with the JWT Authorize button
// =============================================================================

// --- 1. Logging (Serilog — console + rolling file) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
//   Reads "JwtSettings" from appsettings.json. Same SecretKey as IdentityService,
//   so tokens issued there are valid here too.
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<EduFlow.Shared.Auth.JwtForwardingHandler>();

// --- 4. DI: Repositories ---
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<ITimetableRepository, TimetableRepository>();

// --- 5. DI: Services ---
//   Fully-qualify TimetableService to avoid the namespace/class collision
//   (the assembly root namespace is also TimetableSchedulingService).
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<ITimetableService, TimetableSchedulingService.Services.TimetableService>();

// --- 6. Named HttpClients for cross-service calls ---

// IdentityService: validate FacultyID + Role when scheduling a slot
builder.Services.AddHttpClient<IIdentityClient, IdentityClient>("IdentityService", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// CourseCatalogService: validate CourseID is Active when scheduling a slot
builder.Services.AddHttpClient<ICourseClient, CourseClient>("CourseCatalogService", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:CourseCatalogService"]
        ?? throw new InvalidOperationException("ServiceUrls:CourseCatalogService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// --- 7. Controllers + Swagger with JWT 'Authorize' button ---

// Shared AuditClient — posts audit entries to IdentityService
builder.Services.AddHttpClient<EduFlow.Shared.Audit.AuditClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
})
.AddHttpMessageHandler<EduFlow.Shared.Auth.JwtForwardingHandler>();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Suppress ASP.NET's default ProblemDetails for ModelState errors.
        // Controllers/services throw ValidationException; ExceptionMiddleware
        // converts it to the standard EduFlow ApiErrorResponse shape.
        options.SuppressModelStateInvalidFilter = true;
    });

// --- CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Timetable & Scheduling",
        Version = "v1",
        Description = "Manages rooms and class timetables.\n" +
                      "→ Calls IdentityService to validate FacultyID and role.\n" +
                      "→ Calls CourseCatalogService to confirm CourseID is Active."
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
//   Equivalent to "dotnet ef database update" but runs every launch so a
//   fresh clone "just works" with no manual migration step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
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

app.UseAuthentication();   // reads JWT → populates HttpContext.User
app.UseAuthorization();    // enforces [Authorize] attributes

app.MapControllers();

Log.Information("EduFlow TimetableSchedulingService starting on {Urls}",
    string.Join(", ", app.Urls.DefaultIfEmpty("default ports")));

app.Run();
