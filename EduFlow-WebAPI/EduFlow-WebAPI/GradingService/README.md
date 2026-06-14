# EduFlow — Grading & Transcript Service (M6)

Implements the Grading & Transcript Management module from §4.6 of the design doc.

## What's included

| Area | Endpoints |
|---|---|
| Grade entry | `POST /api/grades`, `POST /api/grades/bulk` |
| Reads | `GET /api/grades/{id}`, `GET /api/grades/enrolment/{id}`, `GET /api/grades/semester/{name}` |
| GPA | `GET /api/grades/gpa/{studentId}?enrollments=1,2,3` |
| Grade-change workflow | `POST /api/grade-changes`, `POST /api/grade-changes/{id}/decide`, `GET /api/grade-changes/pending`, `GET /api/grade-changes/grade/{id}` |
| Transcripts | `POST /api/transcripts`, `GET /api/transcripts/{id}`, `GET /api/transcripts/student/{id}/latest`, `GET /api/transcripts/student/{id}/history`, `POST /api/transcripts/{id}/revoke` |
| Reporting feed | `GET /api/grading/summary` (consumed by M8) |

## Local run

```bash
# from the repo root
dotnet restore
dotnet build
dotnet run --project GradingService
# Swagger: http://localhost:5006/swagger
```

The service auto-applies migrations on startup. Update the connection string
in `GradingService/appsettings.json` if you're not using local SQLEXPRESS.

## Auth

Same pattern as M3/M8. JWT must be issued by M1 IdentityService with one of:
`Faculty`, `Registrar`, `DepartmentHead`, `Administrator`, `ComplianceOfficer`,
or `Student` — depending on the endpoint. Faculty enters grades; Registrar
issues transcripts; DepartmentHead/Registrar approve grade changes.

## Grading scale

Deterministic, rule-based:

| Marks | Letter | Points |
|---|---|---|
| 95–100 | O | 10.0 |
| 90–94 | A+ | 9.5 |
| 80–89 | A | 9.0 |
| 70–79 | B+ | 8.0 |
| 60–69 | B | 7.0 |
| 50–59 | C | 6.0 |
| 40–49 | P | 5.0 |
| 0–39 | F | 0.0 |
| — | I | 0.0 (excluded from GPA) |
| — | W | 0.0 (excluded from GPA) |

## Cross-service notes

- **StudentService (M2)** isn't built yet. `IssueTranscript` calls
  `StudentClient.GetEnrolmentsForStudentAsync` and degrades gracefully if M2
  is offline — but transcript issuance will fail with `NO_GRADES_TO_ISSUE`
  when no enrolments can be resolved. Once M2 ships at port 5002 with
  `GET /api/student/{id}/enrolments` returning `EnrolmentDto[]`, transcripts
  will work end-to-end with no code change.
- **AcademicService (M5)** also isn't built yet. The transcript service
  substitutes placeholder course metadata (`Code = "C-{id}"`, 3 credits) when
  M5 is offline. Real values appear automatically when M5 ships at port 5005
  with `GET /api/courses/{id}` returning `CourseDto`.
- **ReportingService (M8)** is already wired — `GradingClient` was added to
  M8 and the `[Authorize]` summary endpoint here serves it.

## Grade-change workflow

1. Faculty submits `POST /api/grade-changes` with the GradeID, new marks, and
   a justifying reason. The Grade row is **NOT** modified.
2. Registrar/DepartmentHead opens `GET /api/grade-changes/pending`.
3. Approver calls `POST /api/grade-changes/{id}/decide` with
   `{"decision":"Approved"|"Rejected","comment":"..."}`. On `Approved`, the
   underlying Grade row is updated atomically. The change request itself is
   never deleted — full audit trail preserved.

## Transcript versioning

Every `POST /api/transcripts` creates a brand-new row with `Version = max+1`
and snapshots all current grades into `CoursesJSON`. Previous `Issued`
transcripts for that student flip to `Superseded`. Revocation flips status
to `Revoked` but keeps the row — auditors get the full history.
