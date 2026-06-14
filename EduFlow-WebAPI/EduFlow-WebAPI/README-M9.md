> **⚠️ Historical document — kept for context only.**
>
> This file describes the M9 NotificationService as it was when first merged. Several details are now out of date:
>
> - **Port:** NotificationService now listens on **5009**, not 5007. (Port 5007 is now FinanceService.)
> - **M9 → M1 wiring:** is **active**. `NotificationServiceImpl.CreateAsync`, `CreateBulkAsync`, and `TaskServiceImpl.CreateAsync` all validate `UserID` against M1 IdentityService before insert (via `Clients/IdentityClient.cs`, using `X-API-Key` auth).
> - **Auth pattern:** M9 calls M1 with `X-API-Key`, not JWT pass-through, because some notification flows run as background tasks without a user JWT.
>
> For current state of the system, see `EduFlow-Project-Handoff.pdf` (the authoritative source) and `CONTRIBUTING.md`.
>
> ---

# M9 NotificationService — Implementation Guide

Your second module, built fresh against the standardization template.

## What's Included

A fully-functional NotificationService with two entities:

### Notification
Per-user notifications with priority, status (Pending/Sent/Read/Dismissed),
optional category and action URL.

### TaskItem (table: Tasks)
Tasks assigned to users with status (Open/InProgress/Completed/Cancelled),
priority, optional due date.

Named `TaskItem` in C# code to avoid clash with `System.Threading.Tasks.Task`.
Database table is still `Tasks`.

## File Map

```
NotificationService/
├── NotificationService.csproj      ← references EduFlow.Shared
├── Program.cs                       ← DI, JWT, middleware pipeline
├── appsettings.json                 ← JwtSettings + ServiceUrls
├── Properties/launchSettings.json   ← port 5007
├── Models/
│   ├── Notification.cs
│   └── TaskItem.cs
├── DTOs/
│   ├── CreateNotificationDto.cs
│   ├── BulkNotificationDto.cs
│   ├── CreateTaskDto.cs
│   └── UpdateTaskDto.cs
├── Data/
│   └── NotificationDbContext.cs
├── Repositories/
│   ├── Interfaces/
│   │   ├── INotificationRepository.cs
│   │   └── ITaskRepository.cs
│   └── Implementations/
│       ├── NotificationRepository.cs
│       └── TaskRepository.cs
├── Services/
│   ├── Interfaces/
│   │   ├── INotificationService.cs
│   │   └── ITaskService.cs
│   └── Implementations/
│       ├── NotificationServiceImpl.cs
│       └── TaskServiceImpl.cs
└── Controllers/
    ├── NotificationController.cs
    └── TaskController.cs
```

21 files total.

## Endpoints

### Notifications

| Method | Path | Auth | Description |
|---|---|---|---|
| GET | `/api/notification` | any role | My notifications (`?unreadOnly=true` to filter) |
| GET | `/api/notification/unread/count` | any role | Unread count for badge |
| GET | `/api/notification/{id}` | owner or admin | One notification |
| POST | `/api/notification` | Admin/Faculty/Registrar/Compliance | Send to one user |
| POST | `/api/notification/bulk` | Admin/Registrar | Send to many users |
| PATCH | `/api/notification/{id}/read` | owner or admin | Mark read |
| POST | `/api/notification/read-all` | any role | Mark all my unread → read |
| DELETE | `/api/notification/{id}` | owner or admin | Soft-delete (dismiss) |

### Tasks

| Method | Path | Auth | Description |
|---|---|---|---|
| GET | `/api/task` | any role | Tasks assigned to me (`?openOnly=true`) |
| GET | `/api/task/created-by-me` | any role | Tasks I assigned to others |
| GET | `/api/task/overdue` | any role | My overdue tasks |
| GET | `/api/task/all` | Admin only | Everyone's tasks |
| GET | `/api/task/{id}` | involved or admin | One task |
| POST | `/api/task` | Admin/Faculty/Registrar/DeptHead | Create + assign |
| PATCH | `/api/task/{id}` | assignee (status only), creator, or admin | Update |
| DELETE | `/api/task/{id}` | creator or admin | Soft-delete |

## How to Apply

### Step 1 — Close Visual Studio

### Step 2 — Branch off development-check

```powershell
cd C:\Users\2487464\source\repos\EduFlow-Web
git checkout development-check
git pull origin development-check
git checkout -b feature/m9-notification-service
```

### Step 3 — Extract the zip

```powershell
cd ..
Expand-Archive -Path "C:\Users\2487464\Downloads\EduFlow-M9-NotificationService.zip" -DestinationPath "C:\Users\2487464\source\repos\EduFlow-Web" -Force
cd EduFlow-Web
```

### Step 4 — Add NotificationService to the solution

Open `EduFlow-WebAPI.slnx` in a text editor. Add this line under the existing `<Project>` entries:

```xml
<Project Path="NotificationService/NotificationService.csproj" />
```

Save the file.

### Step 5 — Build

```powershell
dotnet build
```

Expected: NotificationService and the other 3 services all build clean. Build will produce a warning the first time about EF Core migrations — that's fine, see Step 6.

### Step 6 — Generate the initial migration

The DB doesn't exist yet. Create the first migration:

```powershell
cd NotificationService
dotnet ef migrations add InitialCreate
cd ..
```

If you get "dotnet-ef tool not installed", run:

```powershell
dotnet tool install --global dotnet-ef
```

Then retry the migration command.

### Step 7 — Run M9 (and M1 in another terminal for tokens)

**Terminal 1 — M1 (for JWT):**
```powershell
cd C:\Users\2487464\source\repos\EduFlow-Web\IdentityService
dotnet run
```

**Terminal 2 — M9:**
```powershell
cd C:\Users\2487464\source\repos\EduFlow-Web\NotificationService
dotnet run
```

M9 should listen on **http://localhost:5007**.

EF Core will auto-create the `NotificationService` database on first run.

### Step 8 — Test plan

#### Setup
1. Login on M1 (`http://localhost:5001/swagger`) as admin, get token
2. Open M9 (`http://localhost:5007/swagger`)
3. Click 🔒 Authorize → `Bearer <token>` → Authorize → Close

#### Test A — No JWT (401)
GET `/api/notification` without authorizing.
**Expected:** 401, `errorCode: "AUTH_REQUIRED"`

#### Test B — Send a notification to yourself (200)
POST `/api/notification`:
```json
{
  "userID": 7,
  "title": "Welcome to EduFlow",
  "message": "Your account is now active.",
  "priority": "Medium",
  "category": "System"
}
```
**Expected:** 201 Created with the new Notification.

#### Test C — Get my notifications
GET `/api/notification`
**Expected:** 200 with array containing the one you just sent.

#### Test D — Unread count
GET `/api/notification/unread/count`
**Expected:** `{ "count": 1 }`

#### Test E — Mark as read
PATCH `/api/notification/1/read`
**Expected:** 204 No Content

Then GET `/api/notification/unread/count` → `{ "count": 0 }`.

#### Test F — Bulk announcement
POST `/api/notification/bulk`:
```json
{
  "userIDs": [1, 2, 3, 7],
  "title": "Semester begins Monday",
  "message": "Welcome back!",
  "priority": "Medium",
  "category": "Academic"
}
```
**Expected:** 200 with `{ "sent": 4, ... }`

#### Test G — Validation error (400)
POST `/api/notification` with `"priority": "Bogus"`:
**Expected:** 400, `errorCode: "VALIDATION_FAILED"`, field-level error on Priority.

#### Test H — Wrong role (403)
Login as a Student. Try POST `/api/notification`.
**Expected:** 403, `errorCode: "INSUFFICIENT_ROLE"`

#### Test I — Create a task assigned to yourself
POST `/api/task`:
```json
{
  "title": "Review attendance reports",
  "description": "Q4 attendance audit",
  "assignedToUserID": 7,
  "priority": "High",
  "dueDate": "2026-06-01T17:00:00Z"
}
```
**Expected:** 201 Created.

#### Test J — Update task status
PATCH `/api/task/1`:
```json
{ "status": "InProgress" }
```
**Expected:** 204.

PATCH again with `"status": "Completed"`:
**Expected:** 204. The `completedAt` field should now be populated.

#### Test K — Past due date validation
POST `/api/task` with `"dueDate": "2020-01-01T00:00:00Z"`:
**Expected:** 400, `errorCode: "DUE_DATE_IN_PAST"`

#### Test L — Get overdue tasks
GET `/api/task/overdue`
**Expected:** 200 with empty array (you completed your only task).

If all 12 tests pass, M9 is verified.

### Step 9 — Commit

```powershell
# Ctrl+C in both terminals to stop services
cd C:\Users\2487464\source\repos\EduFlow-Web
Remove-Item README-M9.md   # optional cleanup

git add -A
git commit -m "Add M9 NotificationService — notifications + tasks (Phase 2)

- New service on port 5007, references EduFlow.Shared
- Two entities: Notification and TaskItem (with table 'Tasks')
- Per-user notification feed, bulk announcements, mark-read flow
- Task assignment with assignee/creator/admin authorization rules
- Soft-delete pattern (IsDeleted flag) — preserves audit history
- Standard JWT auth, role-based access, typed exceptions
- TODO hooks for cross-service UserID validation against M1"

git push origin feature/m9-notification-service
```

### Step 10 — Open PR (when ready)

After mentor reviews and you've merged the standardization PR, open a new PR:
- base: `development`
- compare: `feature/m9-notification-service`

---

## Authorization Logic Summary

The authorization rules are intentionally specific to match real workflows:

**Notifications:**
- Anyone can read THEIR own notifications
- Admins can read anyone's notifications (for support)
- Faculty/Registrar/Compliance can SEND notifications to specific users
- Only Admin/Registrar can SEND BULK announcements
- Owner or Admin can mark read or dismiss

**Tasks:**
- Anyone can see tasks assigned to them or created by them
- Only Admin can see ALL tasks system-wide
- Faculty/Registrar/DeptHead/Admin can create+assign tasks
- Assignee can ONLY change status (not retitle, reassign, etc.)
- Only creator or admin can fully edit or delete a task

This matches the design doc's intent — "tasks are accountability artifacts, not collaborative documents."

## What to Wire Up Later

Three TODOs in the code (search for `TODO(M1)`):

1. **NotificationServiceImpl.CreateAsync** — validate UserID exists in M1
2. **NotificationServiceImpl.CreateBulkAsync** — validate each UserID
3. **TaskServiceImpl.CreateAsync** — validate AssignedToUserID exists in M1

These need an `IdentityClient` similar to M8's. Easy 30-minute add when you want it.

## Future Integration Points

When other modules ship, M9 can subscribe to events from them:

- **M2 StudentService:** new student created → welcome notification
- **M3 AttendanceTracking:** attendance falls below 75% → warning to student + advisor
- **M4 FinanceService:** invoice generated → payment reminder
- **M6 GradingService:** grade published → score notification
- **M8 ReportingService:** report generated → "your report is ready"

For MVP, all notifications are created via direct API calls. Event-driven flows can be added in a Phase 3 alongside Ocelot gateway.
