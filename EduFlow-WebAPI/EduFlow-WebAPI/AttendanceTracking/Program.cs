using AttendanceTracking.Clients;
using AttendanceTracking.Data;
using AttendanceTracking.Repositories.Implementations;
using AttendanceTracking.Repositories.Interfaces;
using AttendanceTracking.Services.Implementations;
using AttendanceTracking.Services.Interfaces;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Attendance Tracking (M3)
// =============================================================================

// --- 1. Logging (Serilog) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();

// --- 4. DI: Repositories & Services ---
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();

// --- 4.5. Cross-service HTTP clients (JWT pass-through) ---
//   M3 → M2 StudentService: validates StudentID before recording attendance
//   M3 → M5 CourseCatalogService: validates CourseID before recording attendance
builder.Services.AddTransient<JwtForwardingHandler>();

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

// --- 5. Controllers + Swagger with JWT 'Authorize' button ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Suppress ASP.NET's default ProblemDetails for ModelState errors.
        // Controllers throw ValidationException, ExceptionMiddleware
        // converts to standard EduFlow ApiErrorResponse.
        options.SuppressModelStateInvalidFilter = true;
    });

// --- CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Attendance Tracking",
        Version = "v1",
        Description = "Records and reports student attendance per course."
    });

    // Bearer token scheme — adds the green Authorize button to Swagger UI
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

// --- 6. Auto-migrate database on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
    db.Database.Migrate();
}

// --- 7. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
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
