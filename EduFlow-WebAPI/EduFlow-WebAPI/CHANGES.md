# EduFlow — Bulk Validation + Timetable Auth Doc Patch

Patch 3 — PR-5 (bulk endpoint validation for M3 and M6) plus PR-4 (document Timetable's X-API-Key-only auth choice without changing code).

Extract this zip from the repo root with overwrite enabled. Only modifications and one new file (`TimetableSchedulingService/README.md`). No deletions.

---

## Changes — by file

### PR-5: Bulk endpoint validation (dedupe-then-validate-once)

Both bulk endpoints previously did **no cross-service validation**. A CSV with a typo'd StudentID or CourseID would silently land as an orphan row in M3 (no DB FK to M2/M5 — they're in different DBs!), or get inserted as a Grade row pointing at a non-existent EnrollmentID in M6. The misleading comment in `AttendanceService.RecordBulkAttendance` even claimed "the DB FK constraint will reject it" — which isn't true at all.

**Pattern (from Handoff §7):**

1. Collect distinct upstream IDs from the batch (`StudentID`, `CourseID`, `EnrollmentID`).
2. Validate each distinct ID **once** against the upstream (M2 / M5), not per row.
3. Per-row loop skips rows whose IDs aren't in the validated `HashSet`, recording the failure with the bad ID and reason.
4. Caps cross-service calls at O(distinct IDs) — a 500-row CSV with 20 unique students hits M2 20 times, not 500.

**M3 AttendanceTracking changes:**

- **`Services/Interfaces/IAttendanceService.cs`** — replaced sync `void RecordBulkAttendance(...)` with `Task<BulkAttendanceResult> RecordBulkAttendanceAsync(...)`. Added new `BulkAttendanceResult` class (mirrors `BulkGradeResult` in M6 — same shape, same field names).
- **`Services/Implementations/AttendanceService.cs`** — `RecordBulkAttendanceAsync` now pre-validates distinct StudentIDs against M2 (`StudentExistsAsync`) and distinct CourseIDs against M5 (`CourseExistsAsync`), each in a single pass over the unique IDs. Per-row loop checks against the validated sets, records failures with reasons, distinguishes failures from duplicates (skipped).
- **`Controllers/AttendanceController.cs`** — `BulkUpload` is now `async Task<IActionResult>`. Returns the same shape M6's grades-bulk already returns: `{ message, inserted, skipped, failures }`. Replaces the old `{ message, count }`.

**M6 GradingService changes:**

- **`Services/Interfaces/IGradingService.cs`** — replaced sync `BulkGradeResult RecordBulkGrades(...)` with `Task<BulkGradeResult> RecordBulkGradesAsync(...)`.
- **`Services/Implementations/GradingServiceImpl.cs`** — new `RecordBulkGradesAsync` pre-validates distinct EnrollmentIDs against M2 (`_studentClient.GetEnrolmentAsync`). Per-row loop skips rows for invalid enrolments, records the failure. Duplicates (existing grade for that enrolment) are still counted as `Skipped`, not `Failed`, by design.
- **`Controllers/GradesController.cs`** — `BulkUpload` now `async Task<IActionResult>`. Calls the async service method.

**Response shape change (M3 bulk only):**

Before:
```json
{
  "message": "Bulk attendance uploaded successfully.",
  "count": 5
}
```

After:
```json
{
  "message": "Bulk attendance upload processed.",
  "inserted": 3,
  "skipped": 1,
  "failures": [
    "StudentID 99: student not found in M2 (or M2 unreachable).",
    "CourseID 999: course not found in M5 (or M5 unreachable)."
  ]
}
```

M6's bulk grades was already returning this shape — no breaking change for it.

**Known limitation (carried forward, NOT introduced by this PR):**

M2's `GET /api/student/{id}` endpoint is currently restricted to `Registrar`/`DepartmentHead`/`Administrator` plus the student themselves. **Faculty are not in the list.** That means when Faculty calls M3's bulk endpoint, the underlying `StudentExistsAsync` cross-service call fails with 403 `CROSS_STUDENT_ACCESS`, and the bulk validator treats every StudentID as "not found in M2." This is the same issue the single-row `POST /api/attendance` already has — pre-existing latent bug, exposed more clearly by bulk validation. **Until that's fixed, exercise bulk endpoints as Administrator, not Faculty.** Suggested fix (separate PR): either add Faculty to M2's `GET /api/student/{id}` privileged roles list, OR add a dedicated `GET /api/student/internal/verify/{id}` X-API-Key endpoint to M2 (matching M5's pattern). Documented as a follow-up below.

### PR-4: Timetable auth model — document, don't change

`TimetableSchedulingService` is the only service that uses X-API-Key for **all** of its cross-service calls (no `JwtForwardingHandler` at all). This is structurally inconsistent with M2/M3/M4/M6/M8/M9 which default to JWT pass-through. Without context from the original author, the safest move is to document the choice — not retrofit it — so future contributors aren't surprised.

- **`TimetableSchedulingService/README.md`** *(new file)* — explains the deviation, gives the most likely justification (background timetable generation may not have a user JWT to forward; the calls themselves are existence/role checks well-suited to X-API-Key), notes the conditions that would justify revisiting it, and explicitly disclaims the rationale as a reconstruction by later contributors. Cross-references the global decision tree in CONTRIBUTING.md §5.
- **`CONTRIBUTING.md`** — §5 updated. The stale claim "the key is hardcoded in 10 places" is replaced with the current truth (read from `IConfiguration["InternalApi:Key"]` after PR-2). Added a "Known exception: TimetableSchedulingService" subsection pointing readers at the service README, with the explicit warning that new services should not copy the pattern. Also corrected one stale endpoint URL — M2's grade-link endpoint is `PUT /api/enrollment/{id}/grade`, not `GET /api/enrollment/internal/grade/{id}` which was wrong in the previous version.

---

## Verification steps after applying the patch

Run `dotnet build` — expected: clean build, no new warnings.

### PR-5 — M6 bulk grades (Faculty/Admin)

Get an admin JWT. Hit `POST /api/grades/bulk` with a mix of valid + invalid enrolments:

```json
{
  "records": [
    { "enrollmentID": 1, "marksObtained": 85, "semester": "Fall2026" },
    { "enrollmentID": 99999, "marksObtained": 70, "semester": "Fall2026" },
    { "enrollmentID": 1, "marksObtained": 90, "semester": "Fall2026" }
  ]
}
```

Expected response:

```json
{
  "message": "Bulk grade upload processed.",
  "inserted": 1,
  "skipped": 1,
  "failures": [
    "EnrollmentID 99999: enrolment not found in M2 (or M2 unreachable)."
  ]
}
```

The first row inserts (assuming no existing grade). The second fails validation (no such enrolment). The third is skipped (duplicate enrolment in the same batch).

### PR-5 — M3 bulk attendance (Admin only — see Faculty caveat above)

Get an admin JWT. Hit `POST /api/attendance/bulk`:

```json
{
  "records": [
    { "studentID": 1, "courseID": 1, "date": "2026-05-11", "status": "Present" },
    { "studentID": 99, "courseID": 1, "date": "2026-05-12", "status": "Present" },
    { "studentID": 1, "courseID": 999, "date": "2026-05-13", "status": "Present" }
  ]
}
```

Expected: 1 inserted, 0 skipped, 2 failures (one for the bad StudentID, one for the bad CourseID).

### Negative-path optional test

Stop M2. Re-run the M6 bulk call. Every row should report `enrolment not found in M2 (or M2 unreachable)`. The endpoint still returns 200 — graceful degradation, not 500.

### PR-4 — no functional test needed

Just confirm `TimetableSchedulingService/README.md` lands at the right path and `CONTRIBUTING.md` §5 has the new "Known exception" subsection.

---

## Files in this zip

```
CHANGES.md                                                            (this file)
CONTRIBUTING.md                                                       PR-4 + PR-2 cleanup
TimetableSchedulingService/README.md                                  PR-4 (new)
AttendanceTracking/Services/Interfaces/IAttendanceService.cs          PR-5
AttendanceTracking/Services/Implementations/AttendanceService.cs      PR-5
AttendanceTracking/Controllers/AttendanceController.cs                PR-5 (builds on PR-6 version)
GradingService/Services/Interfaces/IGradingService.cs                 PR-5
GradingService/Services/Implementations/GradingServiceImpl.cs         PR-5
GradingService/Controllers/GradesController.cs                        PR-5 (builds on PR-6 version)
```

9 files. 1 new (`TimetableSchedulingService/README.md`), 8 modified.

---

## What's queued

After this patch lands, the deferred-items list is:

- **Faculty → M2 GET /api/student/{id} access** — newly surfaced by PR-5. Either widen M2's privileged roles list, or add an internal-verify endpoint for student-by-id with X-API-Key. ~30 min.
- **Polly, healthchecks, route/spelling standardisation, containerisation, Ocelot gateway** — all "good engineering when you need it" items. None required for a non-deployed project.

The active codebase queue is genuinely shrinking. After this patch the only real backlog items left are the Faculty-auth one above and the Angular frontend kickoff.
