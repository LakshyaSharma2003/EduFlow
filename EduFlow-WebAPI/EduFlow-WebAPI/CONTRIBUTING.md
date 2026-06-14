# Contributing to EduFlow

> **Read this before creating a new service or PR.** Following these conventions keeps the 9 services consistent so they actually work together.

> **Document status:** Refreshed May 2026. Source of truth for current architecture and wiring is `EduFlow-Project-Handoff.pdf`. If this file and the Handoff disagree, the Handoff wins — and please open a PR to fix this file.

---

## 1. Project Conventions (Locked-In)

These are not suggestions. Diverging from them breaks cross-service calls.

| Topic | Decision |
|---|---|
| **.NET version** | `net8.0` (set in `Directory.Build.props` at root — inherited automatically) |
| **Spelling — DTOs and design docs** | British: `Enrolment`, `Programme` (matches design doc) |
| **Spelling — existing routes** | M2 still exposes American `api/enrollment`; new code should match what the target service actually serves, not the convention. Renaming M2's routes is a pending migration. |
| **Route casing — convention** | Lowercase: `[Route("api/student")]`, never `api/[controller]` |
| **Route casing — existing exception** | M5 CourseCatalog exposes PascalCase `api/Course` and `api/Department`. Callers must match exactly. Pending standardisation. |
| **DTO naming** | `XxxDto`, `CreateXxxDto`, `UpdateXxxDto` |
| **Async methods** | Always end with `Async` |
| **Interfaces** | Always start with `I` (`IUserService`, not `UserServiceInterface`) |
| **Private fields** | Always start with `_` (`_repository`, not `repository` or `m_repository`) |
| **Admin role string** | `"Administrator"` — **never** `"Admin"`. `[Authorize(Roles="Admin")]` silently 403s every admin. |
| **Auth (default)** | JWT pass-through via `JwtForwardingHandler`. Single signing key shared across all services. |
| **Auth (service-to-service)** | `X-API-Key` against `/internal/verify/{id}` endpoints when caller has no user JWT. Key currently hardcoded as `eduflow-internal-key-2025` in 10 files — pending move to config. |
| **Migrations** | `YYYYMMDD_DescriptiveName.cs` |
| **Error responses** | Throw typed exceptions from `EduFlow.Shared.Errors` (`NotFoundException`, `ValidationException`, `ConflictException`, `ForbiddenException`, `UnauthorizedException`). `ExceptionMiddleware` converts to the standard JSON shape. |
| **Error codes** | `UPPER_SNAKE_CASE` (`STUDENT_NOT_FOUND`, `DUPLICATE_RESOURCE`). Frontend matches on `errorCode`, not on the human-readable `detail`. |
| **Audit logging** | Every state change writes an AuditLog entry with `userId` from JWT claims (via `User.GetUserId()` from `CurrentUserExtensions`). Never accept user ID from the request body. |
| **Required Program.cs setting** | `ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true)` — without this, ASP.NET Core intercepts ModelState errors and returns its own ProblemDetails before your controller can throw `ValidationException`. |

---

## 2. Service Port Map

All 9 services are built and live. The canonical identifier is the port number — the M-codes are historical labels assigned ad-hoc and do not line up with design-doc order.

| Module | Service | Port | Database | Status |
|---|---|---|---|---|
| M1 | IdentityService | 5001 | EduFlow_Identity | ✅ Live |
| M2 | StudentService | 5002 | StudentService | ✅ Live |
| M5 | CourseCatalogService | 5003 | CourseCatalogService | ✅ Live |
| — | TimetableSchedulingService | 5004 | (per service appsettings) | ✅ Live |
| M3 | AttendanceTracking | 5005 | AttendanceService | ✅ Live |
| M6 | GradingService | 5006 | GradingService | ✅ Live |
| M4 | FinanceService | 5007 | FinanceService | ✅ Live |
| M8 | ReportingService | 5008 | ReportingService | ✅ Live |
| M9 | NotificationService | 5009 | NotificationService | ✅ Live |
| **Gateway** | Ocelot | 5000 | — | 🔜 Phase 3 |

Database naming follows the service name (with minor historical variation). Auto-migration runs on first launch — fresh clones "just work" without manual `dotnet ef database update`.

When changing a port, **update both ends**: the service's `Properties/launchSettings.json` AND every caller's `ServiceUrls` block in `appsettings.json`. See §7.

---

## 3. How to Create a New EduFlow Service

### Step 1 — Generate the project

```bash
cd EduFlow-Web
dotnet new webapi -n YourService -f net8.0
cd YourService
rm WeatherForecast.cs Controllers/WeatherForecastController.cs
```

### Step 2 — Reference the shared library

```bash
dotnet add reference ../EduFlow.Shared/EduFlow.Shared.csproj
```

### Step 3 — Add common NuGet packages

```bash
dotnet add package Microsoft.EntityFrameworkCore --version 8.0.0
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 8.0.0
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 8.0.0
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.0.0
dotnet add package Swashbuckle.AspNetCore --version 6.5.0
```

(Serilog and JWT come transitively from `EduFlow.Shared`.)

### Step 4 — Folder structure

```
YourService/
├── Controllers/
├── Clients/                   (cross-service HTTP clients, if any)
├── Services/
│   ├── Interfaces/
│   └── Implementations/
├── Repositories/
│   ├── Interfaces/
│   └── Implementations/
├── Models/                    (EF entities, owned by this service)
├── DTOs/                      (request/response types specific to this service)
├── Data/
│   └── AppDbContext.cs
├── Migrations/
├── Properties/
│   └── launchSettings.json    (set applicationUrl to your assigned port)
├── appsettings.json
├── Program.cs
└── YourService.csproj
```

> Cross-service DTOs (`UserDto`, `StudentDto`, `EnrolmentDto`, etc.) live in `EduFlow.Shared.Contracts`. Don't redefine them locally — that defeats the entire shared-library setup.

### Step 5 — `Program.cs` template

```csharp
using EduFlow.Shared.Auth;
using EduFlow.Shared.Logging;
using EduFlow.Shared.Middleware;
using Microsoft.EntityFrameworkCore;
using YourService.Data;
// ... your interfaces / implementations

var builder = WebApplication.CreateBuilder(args);

// --- Logging ---
builder.AddEduFlowSerilog();

// --- Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Authentication (JWT pass-through) ---
builder.Services.AddEduFlowJwtAuth(builder.Configuration);
builder.Services.AddHttpContextAccessor();

// --- DI: Repositories & Services ---
builder.Services.AddScoped<IYourRepository, YourRepository>();
builder.Services.AddScoped<IYourService, YourServiceImpl>();

// --- HttpClients to other EduFlow services (with JWT forwarding) ---
builder.Services.AddTransient<JwtForwardingHandler>();
builder.Services.AddHttpClient<SomeOtherClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:SomeOtherService"]!);
    c.Timeout = TimeSpan.FromSeconds(5);
})
.AddHttpMessageHandler<JwtForwardingHandler>();

// --- API surface ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Required — without this, ASP.NET returns its own ProblemDetails
        // for ModelState errors and our standard error shape is bypassed.
        options.SuppressModelStateInvalidFilter = true;
    });
builder.Services.AddEduFlowCors(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// --- Auto-migrate on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// --- Pipeline (ORDER MATTERS — DO NOT REORDER) ---
app.UseMiddleware<ExceptionMiddleware>();         // 1. catches everything below
app.UseMiddleware<RequestLoggingMiddleware>();    // 2. logs everything below

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(EduFlowCorsExtensions.PolicyName);
app.UseAuthentication();                          // 5. reads JWT
app.UseAuthorization();                           // 6. enforces [Authorize]
app.MapControllers();                             // 7. routes to actions

app.Run();
```

**Critical:** every `builder.Services.AddXxx` must come **before** `var app = builder.Build();`. Anything registered after `Build()` never enters DI and you get an "Unable to resolve service" runtime error.

### Step 6 — `appsettings.json` template

```json
{
  "Logging": { "LogLevel": { "Default": "Information" } },
  "AllowedHosts": "*",
  "JwtSettings": {
    "Issuer":   "EduFlow",
    "Audience": "EduFlowClients",
    "SecretKey": "EduFlowDevOnlySigningKey_AtLeast32CharsLong_DoNotUseInProd!!",
    "ExpiryMinutes": 60
  },
  "ServiceUrls": {
    "IdentityService":      "http://localhost:5001",
    "StudentService":       "http://localhost:5002",
    "CourseCatalogService": "http://localhost:5003",
    "AttendanceService":    "http://localhost:5005",
    "GradingService":       "http://localhost:5006",
    "FinanceService":       "http://localhost:5007",
    "ReportingService":     "http://localhost:5008",
    "NotificationService":  "http://localhost:5009"
  }
}
```

Notes:
- The signing key here is the **dev-only** placeholder. It must match across all services or JWTs issued by M1 won't validate elsewhere. In production, override via env var `JwtSettings__SecretKey`.
- Only include `ServiceUrls` entries you actually call — dead entries lie about the wiring graph.
- Trailing slashes are inconsistent across services today; prefer **no trailing slash** for new entries.
- `appsettings.Development.json` holds the `ConnectionStrings` section and is gitignored.

---

## 4. Controller Conventions

```csharp
[ApiController]
[Route("api/yourthing")]   // ← lowercase, explicit, NEVER api/[controller]
[Authorize]                 // ← default to authenticated; relax per-action with [AllowAnonymous]
public class YourThingController : ControllerBase
{
    private readonly IYourService _service;

    public YourThingController(IYourService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Registrar")]   // role checks at action level
    public async Task<IActionResult> GetAllAsync()
    {
        var items = await _service.GetAllAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "Faculty")]
    public async Task<IActionResult> CreateAsync([FromBody] CreateThingDto dto)   // ← [FromBody] is required
    {
        var userId = User.GetUserId();   // ← from EduFlow.Shared.Auth, NEVER hardcode
        var created = await _service.CreateAsync(dto, userId);
        return CreatedAtAction(nameof(GetByIdAsync), new { id = created.Id }, created);
    }
}
```

**Always annotate `[FromBody]` on POST/PUT bodies.** With `SuppressModelStateInvalidFilter` enabled, a missing `[FromBody]` can hand the service a null `dto` and produce a NullReferenceException instead of a clean validation error.

---

## 5. Auth Pattern Decision Tree

EduFlow uses two auth patterns for cross-service calls. Pick the right one before writing the client.

### Use JWT pass-through (`JwtForwardingHandler`) when…

- The caller is acting on behalf of a logged-in user who already has permission to read the target data.
- You want the downstream service to know which user triggered the call (audit trail, per-user authorisation).
- You don't want to manage a separate secret.

Example: M8 ReportingService → M2 StudentService for the enrolment dashboard. The Registrar viewing the dashboard already has permission to list students; pass their JWT through.

### Use `X-API-Key` against an `/internal/verify/{id}` endpoint when…

- The caller has no user JWT (background jobs, system-driven flows).
- The caller doesn't have direct permission to read the target, but needs a yes/no "does this ID exist with this role?" answer.
- The check needs to work in contexts where requiring a JWT would be wrong.

Example: M2 StudentService validating a `UserID` against M1 IdentityService during student creation. The faculty member creating a student record isn't necessarily allowed to read the full user list.

API-key endpoints in the codebase today:
- `GET /api/user/internal/verify/{id}?role=` (M1)
- `GET /api/Course/internal/verify/{id}` (M5)
- `GET /api/Department/internal/verify/{id}` (M5)
- `PUT /api/enrollment/{id}/grade` (M2 — internal grade-link from M6)

The key value is read from `IConfiguration["InternalApi:Key"]` in every service that participates. The dev default is set in each relevant `appsettings.json`; in production, override via env var `InternalApi__Key`. Every participant must hold the **same** value or calls fail with `401 INVALID_API_KEY`.

### Known exception: TimetableSchedulingService

`TimetableSchedulingService` deviates from the decision tree above: **all** of its cross-service calls use X-API-Key, not JWT pass-through, even where JWT pass-through would be the natural choice. See `TimetableSchedulingService/README.md` for the rationale and the conditions under which this should be revisited. New services should not copy this pattern — default to JWT pass-through and reach for X-API-Key only on a per-call basis where the decision tree above calls for it.

---

## 6. Cross-Service Validation Rules

When you receive a foreign key in a request, validate it against the **service that owns the table**, not just any service that happens to have a related ID.

| FK in your request | Validate against | Endpoint |
|---|---|---|
| `UserID` | M1 IdentityService | `GET /api/user/internal/verify/{id}?role=X` |
| `StudentID` | M2 StudentService | `GET /api/student/{id}` |
| `EnrolmentID` | M2 StudentService | `GET /api/enrollment/{id}` |
| `CourseID` | M5 CourseCatalogService | `GET /api/Course/internal/verify/{id}` |
| `DepartmentID` | M5 CourseCatalogService | `GET /api/Department/internal/verify/{id}` |
| `InvoiceID` | M4 FinanceService | `GET /api/invoice/{id}` |

**Common mistake:** validating `StudentID` against the User table (M1). A `StudentID` is NOT a `UserID` — they are separate ID spaces. Faculty have `UserID` but no `StudentID`. `Student.UserID` is a foreign key from M2 → M1.

For graceful degradation on *read-only* aggregations (dashboards), wrap calls in `SafeCallAsync` / `SafeCallSingleAsync` (see `ReportingService/Services/Implementations/ReportService.cs`). For *write* paths, do not swallow failures — throw `NotFoundException` so the client knows the FK was bad.

---

## 7. Port-Reorder Checklist

Port reorders cause more bugs than any other kind of refactor in this codebase, because they touch two unrelated files in two different services. When you change a service's listening port:

1. Update **`<Service>/Properties/launchSettings.json`** — the `http` profile's `applicationUrl`.
2. Grep every other service's **`appsettings.json`** for the old port, and update each `ServiceUrls.*` entry that referenced it.
3. Restart **every** service in the multi-startup config — stale clients hold stale base addresses until restart.
4. Smoke-test at least one cross-service call into the changed service (a `POST` that triggers a validation against it is ideal — the 404 will be loud if the URL is wrong).
5. If the wiring map document is current, update it too.

Symptom you missed step 2: a cross-service call returns 404 from "the wrong service" — sometimes another running service answers on the old port and gives a confusingly-shaped 404.

---

## 8. Branching & PR Etiquette

1. Active integration branch: `development-check`. Direct commits allowed for tested fixes.
2. `development` and `main` are protected. Phase milestones merged from `development-check` to `development`; production releases from `development` to `main`.
3. For non-trivial work, branch `feature/short-name` off `development-check` and open a PR back.
4. Run `dotnet build` and `dotnet ef migrations add <Name>` before pushing. CI is not in place yet — manual diligence is required.
5. **Close Visual Studio before `git checkout`** — VS holds DLL file locks and you'll get "process cannot access" errors switching branches with the solution open.
6. Never commit `appsettings.Development.json`, `bin/`, `obj/`, or `Logs/`. They are in `.gitignore` for a reason.
7. Never commit a real value for `Bootstrap:SetupKey` in `IdentityService/appsettings.json` — leave it empty in source; set via env var `Bootstrap__SetupKey` for first-admin registration on a fresh deployment.
8. PR title format: `[M<n>] Short description` — e.g. `[M2] Add Student CRUD endpoints`. Use no emoji.

---

## 9. Common Pitfalls (Lessons From Real Bugs)

These have all shipped and been fixed. Don't repeat them.

- **Missing `[FromBody]`** → null DTO + NRE instead of validation error.
- **`HttpClient` registration after `Build()`** → "Unable to resolve service" at runtime.
- **Stale `ServiceUrls` after a port reorder** → cross-service 404s, sometimes from the wrong service.
- **British vs American spelling drift** (`enrolment` vs `enrollment`, `api/courses` vs `api/Course`) → broken wirings. Match what the target actually exposes.
- **HTTP 200 alone doesn't prove a wiring works.** `SafeCallAsync` graceful degradation can return placeholder data with status 200. Always check the cross-service log line in `{Service}/Logs/log-YYYYMMDD.txt`.
- **Hardcoded user IDs in writes** (`recordedBy = 1`). Always use `User.GetUserId()` from the JWT.
- **Exception constructor signature mismatch.** `NotFoundException` is 3-arg (`errorCode, resourceType, resourceId`), not 2-arg. Check existing patterns before throwing.
- **Soft-delete missing one of two fields** — set both `Status` and `IsDeleted` together.
- **Unconditional `throw` inside a conditional block** — the CS0162 unreachable-code warning was the clue. Don't dismiss compiler warnings as harmless.

---

## 10. When in Doubt

Ask in the team channel before inventing a new pattern. The whole point of `EduFlow.Shared` is that we solve a problem **once** and every service inherits the solution. If you find yourself copy-pasting middleware or DTOs between services, stop and lift it into the shared library instead.

For deeper context (architecture, full wiring inventory, recent work, backlog), read `EduFlow-Project-Handoff.pdf` at the repo root.
