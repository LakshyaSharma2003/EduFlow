using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using ReportingService.Clients;
using ReportingService.Data;
using ReportingService.Repositories.Implementations;
using ReportingService.Repositories.Interfaces;
using ReportingService.Services.Implementations;
using ReportingService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Reporting, KPIs & Audit Packages (M8)
// =============================================================================

// --- 1. Logging (Serilog) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<JwtForwardingHandler>();

// --- 4. DI: Repositories & Services ---
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IKPIRepository, KPIRepository>();
builder.Services.AddScoped<IAuditPackageRepository, AuditPackageRepository>();

builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IKPIService, KPIService>();
builder.Services.AddScoped<IAuditPackageService, AuditPackageService>();

// --- 5. HTTP Clients with JWT pass-through ---
//   Each client points to a sibling service. JwtForwardingHandler attaches
//   the user's incoming JWT to outgoing calls so the called service knows
//   who's asking. All 5 sibling clients are live.

builder.Services.AddHttpClient<IdentityClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

builder.Services.AddHttpClient<AttendanceClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:AttendanceService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// M2 StudentService — enrolment counts + student department/status breakdowns
// for the enrolment dashboard.
builder.Services.AddHttpClient<StudentClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:StudentService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

builder.Services.AddHttpClient<GradingClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:GradingService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

builder.Services.AddHttpClient<FinanceClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:FinanceService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// --- 6. CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

// --- 7. Controllers + Swagger with JWT 'Authorize' button ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Reporting, KPIs & Audit Packages",
        Version = "v1",
        Description = "Aggregates data from sibling services into dashboards."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Paste your JWT token here. Example: eyJhbGci..."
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
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// --- 9. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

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

app.Run();
