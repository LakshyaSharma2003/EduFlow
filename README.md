# EduFlow

EduFlow is a role-based education management platform built as an Angular frontend backed by a .NET 8 microservice ecosystem. It covers identity and access control, student records, course catalog management, timetable scheduling, attendance, grading, finance, reporting, notifications, and an Ocelot API gateway.

## Repository Structure

```text
EduFlow/
|-- eduflow-main/
|   `-- eduflow-main/                  # Angular 20 frontend
|       |-- src/app/                   # Angular application source
|       |-- src/environments/          # Frontend environment config
|       |-- angular.json               # Angular workspace config
|       `-- package.json               # Frontend dependencies and scripts
|
`-- EduFlow-WebAPI/
    `-- EduFlow-WebAPI/                # .NET 8 backend solution
        |-- EduFlow-WebAPI.slnx        # Backend solution file
        |-- Directory.Build.props      # Shared .NET build settings
        |-- EduFlow.Shared/            # Shared auth, errors, middleware, contracts
        |-- EduFlowGateway/            # Ocelot API gateway
        |-- IdentityService/           # M1: users, auth, roles, audit logs
        |-- StudentService/            # M2: students and enrollments
        |-- CourseCatalogService/      # M5: courses, departments, curricula
        |-- TimetableSchedulingService/# timetable and room scheduling
        |-- AttendanceTracking/        # M3: attendance records and summaries
        |-- GradingService/            # M6: grades, transcripts, grade changes
        |-- FinanceService/            # M4: invoices, payments, scholarships
        |-- ReportingService/          # M8: reports, KPIs, audit packages
        `-- NotificationService/       # M9: notifications and task assignments
```

## Tech Stack

### Frontend

- Angular 20
- TypeScript 5.9
- RxJS
- Angular Router
- Angular standalone components
- Angular HTTP interceptors
- Browser local storage for JWT session state
- CSS custom properties for theme handling

### Backend

- .NET 8
- ASP.NET Core Web API
- Entity Framework Core 8
- SQL Server / SQL Server Express
- Ocelot API Gateway
- JWT authentication and role-based authorization
- Serilog logging
- Swagger / OpenAPI
- Shared middleware for error handling and request logging
- Shared contracts and exception types through `EduFlow.Shared`

## Backend Service Map

| Service | Port | Responsibility |
|---|---:|---|
| EduFlowGateway | 5000 | Single API entry point for the frontend |
| IdentityService | 5001 | Login, JWT issuance, users, roles, audit logs |
| StudentService | 5002 | Student profiles and enrollments |
| CourseCatalogService | 5003 | Courses, departments, and curricula |
| TimetableSchedulingService | 5004 | Rooms and timetable entries |
| AttendanceTracking | 5005 | Attendance records and summaries |
| GradingService | 5006 | Grades, transcripts, and grade-change workflows |
| FinanceService | 5007 | Invoices, payments, refunds, scholarships |
| ReportingService | 5008 | Reports, KPIs, audit packages, dashboards |
| NotificationService | 5009 | Notifications and assigned tasks |

The frontend is configured to call the gateway at `http://localhost:5000`.

## Key Architecture

- The frontend uses protected Angular routes with role-based guards.
- The gateway routes requests from clean frontend paths such as `/student`, `/invoice`, and `/notification` to downstream service paths such as `/api/student`, `/api/invoice`, and `/api/notification`.
- Backend services use JWT authentication for user-driven requests.
- Some service-to-service validation endpoints use an internal API key where a background/system flow does not have a user JWT.
- Each service owns its own database context and migrations.
- Common middleware, authentication helpers, contracts, audit helpers, and typed errors live in `EduFlow.Shared`.
- Services follow repository and service layers:
  - `Controllers/`
  - `Services/Interfaces/`
  - `Services/Implementations/`
  - `Repositories/Interfaces/`
  - `Repositories/Implementations/`
  - `Models/`
  - `DTOs/`
  - `Data/`

## Main Frontend Areas

The Angular routing model is organized around user roles:

- Student dashboard, courses, timetable, attendance, grades, finance, notifications
- Faculty dashboard, grading, attendance, notifications
- Registrar dashboard, enrollments, students, timetable, courses, notifications
- Department Head dashboard, courses, workload, performance, notifications
- Finance Officer dashboard, invoices, scholarships, reconciliation, notifications
- Compliance dashboard, audit, reports, logs, notifications
- System Administrator dashboard, IAM, departments, configuration, notifications

## Running the Frontend

```powershell
cd eduflow-main\eduflow-main
npm install
npm start
```

The Angular dev server normally runs at:

```text
http://localhost:4200
```

## Running the Backend

From the backend solution folder:

```powershell
cd EduFlow-WebAPI\EduFlow-WebAPI
dotnet restore
dotnet build
```

Run individual services from their project folders, for example:

```powershell
cd IdentityService
dotnet run
```

To use the frontend through a single API base URL, run the gateway as well:

```powershell
cd EduFlowGateway
dotnet run
```

Each service contains its own `Program.cs`, `appsettings.json`, EF Core setup, dependency injection, middleware pipeline, and Swagger configuration.

## Configuration Notes

- `appsettings.json` files contain non-secret shared configuration.
- `appsettings.Development.json` files are local environment files and are ignored by Git.
- Generated folders such as `bin/`, `obj/`, `Logs/`, `node_modules/`, `.angular/`, and `dist/` are ignored.
- The development JWT signing key must match across the gateway and backend services.
- SQL Server connection strings should be configured locally through ignored development settings or environment variables.

## Important Conventions

- Backend target framework: `net8.0`
- Controller routes are explicit, usually lowercase, with a few existing historical exceptions such as Course Catalog routes.
- Admin role string is `Administrator`.
- API errors are returned through shared typed exceptions and standard error response middleware.
- Error codes use `UPPER_SNAKE_CASE`.
- Write operations should use the authenticated user ID from JWT claims rather than accepting user IDs from request bodies.
- Cross-service foreign keys should be validated against the service that owns the entity.

## Useful Commands

```powershell
# Frontend
cd eduflow-main\eduflow-main
npm install
npm start
npm run build

# Backend
cd EduFlow-WebAPI\EduFlow-WebAPI
dotnet restore
dotnet build

# Run gateway
cd EduFlow-WebAPI\EduFlow-WebAPI\EduFlowGateway
dotnet run

# Run identity service
cd EduFlow-WebAPI\EduFlow-WebAPI\IdentityService
dotnet run
```

## Current Notes

This repository contains both the frontend and backend project trees. The backend is organized as a complete multi-service .NET solution. The frontend currently includes the Angular workspace, route definitions, authentication service, guards, interceptors, environment config, shared models, and theme service.
