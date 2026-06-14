using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using NotificationService.BackgroundServices;
using NotificationService.BackgroundServices.Triggers;
using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.Repositories.Implementations;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Implementations;
using NotificationService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap - Notifications & Tasks (M9)
// =============================================================================

// --- 1. Logging (Serilog) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();

// --- 4. DI: Repositories & Services ---
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();

builder.Services.AddScoped<INotificationService, NotificationServiceImpl>();
builder.Services.AddScoped<ITaskService, TaskServiceImpl>();

// --- 4.5. Cross-service HTTP clients (X-API-Key, no user JWT) ---

// IdentityService - existing
builder.Services.AddHttpClient<NotificationService.Clients.IdentityClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
});

// AttendanceService - typed client
builder.Services.AddHttpClient<AttendanceClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:AttendanceService"]!);
    c.Timeout = TimeSpan.FromSeconds(15);
});

// FinanceService - typed client
builder.Services.AddHttpClient<FinanceClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:FinanceService"]!);
    c.Timeout = TimeSpan.FromSeconds(15);
});

// StudentClient hits TWO services (Student + CourseCatalog). Register both as
// NAMED HttpClients so StudentClient can pick the right one for each call.
builder.Services.AddHttpClient("StudentService", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:StudentService"]!);
    c.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient("CourseCatalogService", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:CourseCatalogService"]!);
    c.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<StudentClient>();

// --- 4.6. Notification triggers (DI'd into the background worker) ---
builder.Services.AddScoped<LowAttendanceTrigger>();
builder.Services.AddScoped<FeeDueDateTrigger>();
builder.Services.AddScoped<EnrollmentDeadlineTrigger>();

// --- 4.7. Background worker - runs the triggers on a schedule ---
builder.Services.AddHostedService<NotificationTriggerWorker>();

// --- 5. CORS - single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

// --- 6. Controllers + Swagger with JWT 'Authorize' button ---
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
        Title = "EduFlow - Notifications & Tasks",
        Version = "v1",
        Description = "Per-user notifications, announcements, and task management."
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

// --- 7. Auto-migrate database on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    db.Database.Migrate();
}

// --- 8. Pipeline (ORDER MATTERS - DO NOT REORDER) ---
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
