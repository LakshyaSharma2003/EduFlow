using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using FinanceService.Data;
using FinanceService.Repositories.Implementations;
using FinanceService.Repositories.Interfaces;
using FinanceService.Services.Implementations;
using FinanceService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow Service Bootstrap — Finance & Tuition Billing (M4)
//  Port: 5004
//  Database: FinanceDB (SQL Server, .\SQLEXPRESS)
// =============================================================================

// --- 1. Logging (Serilog) ---
builder.AddEduFlowSerilog();

// --- 2. Database ---
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. JWT Authentication & Authorization ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();

// --- 4. DI: Repositories & Services ---
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IScholarshipRepository, ScholarshipRepository>();

builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IScholarshipService, ScholarshipService>();

// M2 StudentService — validates StudentID before creating invoices and scholarships.
builder.Services.AddTransient<JwtForwardingHandler>();
builder.Services.AddHttpClient<FinanceService.Clients.StudentClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:StudentService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// Shared AuditClient — posts audit entries to IdentityService
builder.Services.AddHttpClient<EduFlow.Shared.Audit.AuditClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"]!);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// --- 5. CORS — single source of truth in EduFlow.Shared ---
builder.Services.AddEduFlowCors(builder.Configuration);

// --- 6. Controllers + Swagger with JWT 'Authorize' button ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Suppress ASP.NET's default ProblemDetails for ModelState errors.
        // Controllers throw ValidationException so middleware emits ApiErrorResponse.
        options.SuppressModelStateInvalidFilter = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduFlow — Finance & Tuition Billing (M4)",
        Version = "v1",
        Description = "Tuition invoices, payments, scholarships, refunds, and the finance summary feed for M8."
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
    var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
    db.Database.Migrate();
}

// --- 8. Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();          // FIRST — catches every exception
app.UseMiddleware<RequestLoggingMiddleware>();     // SECOND — logs every request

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
