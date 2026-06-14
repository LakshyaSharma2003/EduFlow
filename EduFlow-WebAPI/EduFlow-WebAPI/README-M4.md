> **⚠️ Historical document — kept for context only.**
>
> This file describes the M4 FinanceService as it was when first merged. Several details are now out of date:
>
> - **Port:** FinanceService now listens on **5007**, not 5004. (Port 5004 is now TimetableSchedulingService.)
> - **Database:** the connection string in `appsettings.json` now points to `FinanceDb`; the historical name `FinanceDB` may still appear in older comments.
> - **M4 → M2 wiring:** is now **active**. The `AddHttpClient<StudentClient>` block in `FinanceService/Program.cs` is uncommented, and `InvoiceService.CreateAsync` / `ScholarshipService.CreateAsync` validate `StudentID` against M2 before creating the row.
> - **M8 → M4 wiring:** is also **active** — `ReportingService/Clients/FinanceClient.cs` exists and the finance dashboard consumes `/api/finance/summary`.
> - **Old `FinanceAndBillingAPI/` folder:** the pre-standardisation attempt mentioned below has long been removed.
>
> For current state of the system, see `EduFlow-Project-Handoff.pdf` (the authoritative source) and `CONTRIBUTING.md`.
>
> ---

# M4 FinanceService — Build Output

This zip contains the full EduFlow-Web repo with the new **M4 FinanceService** merged in. Just extract and you're ready to commit + run.

---

## What was added / changed

**1. New project:** `FinanceService/` — the M4 microservice on port **5004**, database **FinanceDB**.

```
FinanceService/
├── FinanceService.csproj          # references EduFlow.Shared, EF Core, Swagger
├── FinanceService.http            # smoke-test requests for every endpoint
├── Program.cs                     # standard bootstrap (Serilog, JWT, EF, Swagger)
├── appsettings.json               # FinanceDB connection + JwtSettings
├── appsettings.Development.json
├── Properties/launchSettings.json # http://localhost:5004
├── Models/
│   ├── Invoice.cs
│   ├── Payment.cs
│   └── Scholarship.cs
├── Data/FinanceDbContext.cs
├── DTOs/                          # Create / Update / Bulk / Refund DTOs
├── Repositories/
│   ├── Interfaces/                # IInvoiceRepository, IPaymentRepository, IScholarshipRepository
│   └── Implementations/
├── Services/
│   ├── Interfaces/                # IInvoiceService, IPaymentService, IScholarshipService
│   └── Implementations/
├── Controllers/
│   ├── InvoiceController.cs       # POST/GET/PATCH/DELETE on /api/invoice
│   ├── PaymentController.cs       # POST/GET on /api/payment, /api/payment/{id}/refund
│   ├── ScholarshipController.cs   # POST/GET/PATCH/DELETE on /api/scholarship
│   └── FinanceController.cs       # GET /api/finance/summary  ← M8 consumes this
└── Clients/StudentClient.cs       # placeholder for M2 wiring (commented in Program.cs)
```

**2. New shared DTO:** `EduFlow.Shared/Contracts/FinanceSummaryDto.cs` — required so M8 ReportingService can deserialize the `/api/finance/summary` response. Mirrors the shape pattern of `AttendanceSummaryDto` and `GradeBucketSummaryDto`.

**3. Solution registration:** `EduFlow-WebAPI.slnx` updated to include `FinanceService/FinanceService.csproj`.

**4. Untouched on purpose:** the old `FinanceAndBillingAPI/` folder (the pre-standardisation attempt). It's not in the solution and doesn't reference `EduFlow.Shared`. Your team can decide whether to delete it in a follow-up commit.

---

## Post-extract checklist (PowerShell, on your Windows box)

```powershell
# 1. From the repo root — get latest
git checkout development-check
git pull origin development-check

# 2. Branch
git checkout -b feature/finance-service

# 3. Drop in the new content
#    (assuming you extracted this zip into the repo; overwrite when prompted)

# 4. Generate the EF migration (handoff Step 6)
cd FinanceService
dotnet ef migrations add InitialCreate
dotnet ef database update    # creates FinanceDB on .\SQLEXPRESS

# 5. Run it
dotnet run
# Open http://localhost:5004/swagger
```

**Note on the auto-migrate:** `Program.cs` calls `db.Database.Migrate()` on startup. That works only **after** the `dotnet ef migrations add InitialCreate` step has produced the `Migrations/` folder. The handoff explicitly calls this out (Step 6), so I've left the migrations to be generated on your machine — they're tied to the EF Core tooling version installed there.

---

## What's implemented

### Endpoints (per the handoff spec)

| Method  | Route                                  | Roles                                          |
|---------|----------------------------------------|------------------------------------------------|
| POST    | `/api/invoice`                         | FinanceOfficer, Administrator                  |
| POST    | `/api/invoice/bulk`                    | FinanceOfficer, Administrator                  |
| GET     | `/api/invoice/{id}`                    | FinanceOfficer, Admin, ComplianceOfficer       |
| GET     | `/api/invoice/student/{studentId}`     | FinanceOfficer, Admin, Registrar               |
| GET     | `/api/invoice/unpaid`                  | FinanceOfficer, Administrator                  |
| GET     | `/api/invoice/overdue`                 | FinanceOfficer, Administrator                  |
| PATCH   | `/api/invoice/{id}`                    | FinanceOfficer, Administrator                  |
| DELETE  | `/api/invoice/{id}`                    | Administrator                                  |
| POST    | `/api/payment`                         | FinanceOfficer, Administrator                  |
| GET     | `/api/payment/{id}`                    | FinanceOfficer, Admin, ComplianceOfficer       |
| GET     | `/api/payment/invoice/{invoiceId}`     | FinanceOfficer, Admin, ComplianceOfficer       |
| GET     | `/api/payment/student/{studentId}`     | FinanceOfficer, Admin, Registrar               |
| POST    | `/api/payment/{id}/refund`             | FinanceOfficer, Administrator                  |
| POST    | `/api/scholarship`                     | FinanceOfficer, Administrator                  |
| GET     | `/api/scholarship/{id}`                | FinanceOfficer, Admin, ComplianceOfficer       |
| GET     | `/api/scholarship/student/{studentId}` | FinanceOfficer, Admin, Registrar               |
| PATCH   | `/api/scholarship/{id}`                | FinanceOfficer, Administrator                  |
| DELETE  | `/api/scholarship/{id}`                | Administrator                                  |
| **GET** | **`/api/finance/summary`** ⭐           | **Admin, FinanceOfficer, ComplianceOfficer, Registrar** |

⭐ = the one M8 ReportingService depends on. Supports optional `?from=...&to=...` filters.

### Business rules implemented

- **Invoice status auto-recalculation** after every payment / refund: `Issued` → `PartiallyPaid` → `Paid`, with `Overdue` derived from `DueDate` vs `UtcNow`. `Cancelled` and `Refunded` are terminal admin states and aren't auto-overwritten.
- **Overpayment guard:** `INVALID_AMOUNT` if `paid + this attempt > invoice.Amount`.
- **Refunds:** support partial refunds via cumulative `RefundedAmount`; full refund flips status to `Refunded`. `REFUND_EXCEEDS_PAYMENT` blocks > original amount.
- **Bulk invoice import:** silently skips invalid rows (mirrors M3's bulk attendance behaviour) so a single bad row doesn't fail the whole semester batch.
- **Soft-delete everywhere:** `IsDeleted=true` rather than DELETE — audit history preserved.
- **`IssuedBy` / `RecordedBy` / `AwardedBy`** always come from `User.GetUserId()` — never trusted from the request body (the M3 hardcoded-user-ID lesson).

### Error codes used (per handoff §8)

`VALIDATION_FAILED`, `INVOICE_NOT_FOUND`, `PAYMENT_NOT_FOUND`, `SCHOLARSHIP_NOT_FOUND`, `INVOICE_ALREADY_PAID`, `INVOICE_CANCELLED`, `INVALID_AMOUNT`, `DUE_DATE_IN_PAST`, `REFUND_EXCEEDS_PAYMENT`, `PAYMENT_NOT_REFUNDABLE`, `INVALID_DATE_RANGE`. Plus the inherited `AUTH_REQUIRED`, `INSUFFICIENT_ROLE`, `INTERNAL_ERROR`, `UPSTREAM_UNAVAILABLE` from `EduFlow.Shared`.

### Cross-service wiring

- **M4 → M2 (StudentService):** `Clients/StudentClient.cs` is in place but **not** registered in `Program.cs` — M2 isn't shipped yet. When M2 is live, uncomment the `AddHttpClient<StudentClient>` block in `Program.cs` and the validation calls in `InvoiceService.CreateAsync` / `ScholarshipService.CreateAsync`.
- **M8 → M4:** Madhava will add a `FinanceClient` in M8 once your PR lands. Same pattern as the existing `AttendanceClient` and `GradingClient` in `ReportingService/Clients/`.

### Standardisation checklist (per handoff §2)

- ✅ `EduFlow.Shared` referenced via `<ProjectReference>`
- ✅ `AddEduFlowSerilog`, `AddEduFlowJwtAuth` used
- ✅ `ExceptionMiddleware` first, `RequestLoggingMiddleware` second
- ✅ `SuppressModelStateInvalidFilter = true`
- ✅ Lowercase routes (`api/invoice`, `api/payment`, `api/scholarship`, `api/finance`)
- ✅ Role string `Administrator` (not `Admin`)
- ✅ `User.GetUserId()` used for all `*By` fields
- ✅ Typed exceptions thrown — no per-controller try/catch
- ✅ UPPER_SNAKE_CASE error codes
- ✅ Soft-delete with `IsDeleted` flag
- ✅ `DateTime.UtcNow` everywhere
- ✅ `EduFlow.Shared.Contracts.InvoiceDto` / `PaymentDto` honoured (no local duplicates of the shared shapes)
- ✅ `FinanceSummaryDto` added to `EduFlow.Shared.Contracts`

---

## Quick smoke test

```powershell
# Terminal 1 — start M1
cd IdentityService ; dotnet run

# Browser: http://localhost:5001/swagger
#   POST /api/auth/login with admin@test.com / TestPass123!
#   copy the JWT from the response

# Terminal 2 — start M4
cd FinanceService ; dotnet run

# Browser: http://localhost:5004/swagger
#   click Authorize, paste:  Bearer <jwt>
#   try POST /api/invoice  →  POST /api/payment  →  GET /api/finance/summary
```

The `FinanceService.http` file at the project root has ready-made requests for every endpoint — just paste your JWT into the `@token` variable at the top.

Good luck with the PR! 🎉
