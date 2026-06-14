using CourseCatalogService.Clients;
using CourseCatalogService.Repositories;
using CourseCatalogService.Services;
using CourseCatalogService.Data;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;

// =============================================================================
//  EduFlow Service Bootstrap — Course Catalog & Curriculum Management (M3)
// =============================================================================
//  Cross-cutting setup (JWT, Serilog, exception middleware) lives in
//  EduFlow.Shared. This file only contains what is unique to M3:
//    - AppDbContext (CourseCatalog DB)
//    - DI bindings for M3 repositories, services, HTTP clients
//    - Named HttpClient to M1 (IdentityService) for HOD validation
//    - Swagger with JWT Authorize button
// =============================================================================

var builder = WebApplication.CreateBuilder(args);

// --- 1. Logging (Serilog — console + rolling file) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
//   Reads JwtSettings from appsettings.json — same secret key as M1 so
//   tokens issued by IdentityService are valid here too.
builder.Services.AddEduFlowJwtAuth(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<EduFlow.Shared.Auth.JwtForwardingHandler>();

// --- 4. DI: Repositories ---
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICurriculumRepository, CurriculumRepository>();

// --- 5. DI: Services ---
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICurriculumService, CurriculumService>();

// --- 6. HTTP Client: IdentityService (M1) ---
//   Used to verify that the UserID supplied as HOD on a Department actually
//   exists and has an appropriate role (DepartmentHead) in M1.
builder.Services.AddHttpClient<IUserServiceClient, UserServiceClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Shared AuditClient — posts audit entries to IdentityService
builder.Services.AddHttpClient<EduFlow.Shared.Audit.AuditClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:IdentityService"]
        ?? throw new InvalidOperationException("ServiceUrls:IdentityService is not configured."));
})
.AddHttpMessageHandler<EduFlow.Shared.Auth.JwtForwardingHandler>();

// --- 7. Controllers + Swagger ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Suppress ASP.NET's default ProblemDetails for ModelState errors.
        // Controllers throw ValidationException; ExceptionMiddleware converts
        // it to the standard EduFlow ApiErrorResponse shape.
        options.SuppressModelStateInvalidFilter = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Course Catalog & Curriculum Management",
        Version = "v1",
        Description = "Manages departments, courses, and curricula. Calls M1 (IdentityService) to validate HOD UserIDs."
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

builder.Services.AddEduFlowCors(builder.Configuration);

var app = builder.Build();

// --- 8. Auto-migrate database on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// --- 9. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();         // 1st — catches everything below
app.UseMiddleware<RequestLoggingMiddleware>();    // 2nd — logs everything below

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

Log.Information("EduFlow CourseCatalogService starting on {Urls}",
    string.Join(", ", app.Urls.DefaultIfEmpty("default ports")));

app.Run();
