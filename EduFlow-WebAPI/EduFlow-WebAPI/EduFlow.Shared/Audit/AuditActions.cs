namespace EduFlow.Shared.Audit;

/// <summary>
/// Centralised audit action constants used by every service.
/// Using constants prevents typos and makes audit log queries predictable —
/// e.g.  SELECT * FROM AuditLogs WHERE Action = 'GRADE_RECORDED'
///
/// Naming convention:  RESOURCE_VERB
/// Groups:
///   Identity    — LOGIN, REGISTER, PASSWORD_CHANGE, MFA_*, ASSIGN_ROLE
///   Student     — STUDENT_CREATED, STUDENT_UPDATED, STUDENT_SUSPENDED, STUDENT_GRADUATED
///   Enrollment  — ENROLLMENT_CREATED, ENROLLMENT_BULK, ENROLLMENT_DROPPED
///   Course      — COURSE_CREATED, COURSE_UPDATED, COURSE_DELETED
///   Curriculum  — CURRICULUM_CREATED, CURRICULUM_UPDATED, CURRICULUM_DELETED
///   Department  — DEPARTMENT_CREATED, DEPARTMENT_UPDATED, DEPARTMENT_DELETED
///   Timetable   — TIMETABLE_CREATED, TIMETABLE_UPDATED, TIMETABLE_DELETED
///   Room        — ROOM_CREATED, ROOM_UPDATED, ROOM_DELETED
///   Attendance  — ATTENDANCE_RECORDED, ATTENDANCE_BULK
///   Grade       — GRADE_RECORDED, GRADE_BULK, GRADE_CHANGE_REQUESTED, GRADE_CHANGE_DECIDED
///   Transcript  — TRANSCRIPT_ISSUED, TRANSCRIPT_REVOKED
///   Invoice     — INVOICE_CREATED, INVOICE_BULK, INVOICE_UPDATED, INVOICE_DELETED
///   Payment     — PAYMENT_RECORDED, PAYMENT_REFUNDED
///   Scholarship — SCHOLARSHIP_CREATED, SCHOLARSHIP_UPDATED, SCHOLARSHIP_DELETED
/// </summary>
public static class AuditActions
{
    // ── Student ──────────────────────────────────────────────────────────────
    public const string StudentCreated = "STUDENT_CREATED";
    public const string StudentUpdated = "STUDENT_UPDATED";
    public const string StudentSuspended = "STUDENT_SUSPENDED";
    public const string StudentGraduated = "STUDENT_GRADUATED";

    // ── Enrollment ───────────────────────────────────────────────────────────
    public const string EnrollmentCreated = "ENROLLMENT_CREATED";
    public const string EnrollmentBulk = "ENROLLMENT_BULK";
    public const string EnrollmentDropped = "ENROLLMENT_DROPPED";

    // ── Course ───────────────────────────────────────────────────────────────
    public const string CourseCreated = "COURSE_CREATED";
    public const string CourseUpdated = "COURSE_UPDATED";
    public const string CourseDeleted = "COURSE_DELETED";

    // ── Curriculum ───────────────────────────────────────────────────────────
    public const string CurriculumCreated = "CURRICULUM_CREATED";
    public const string CurriculumUpdated = "CURRICULUM_UPDATED";
    public const string CurriculumDeleted = "CURRICULUM_DELETED";

    // ── Department ───────────────────────────────────────────────────────────
    public const string DepartmentCreated = "DEPARTMENT_CREATED";
    public const string DepartmentUpdated = "DEPARTMENT_UPDATED";
    public const string DepartmentDeleted = "DEPARTMENT_DELETED";

    // ── Timetable ────────────────────────────────────────────────────────────
    public const string TimetableCreated = "TIMETABLE_CREATED";
    public const string TimetableUpdated = "TIMETABLE_UPDATED";
    public const string TimetableDeleted = "TIMETABLE_DELETED";

    // ── Room ─────────────────────────────────────────────────────────────────
    public const string RoomCreated = "ROOM_CREATED";
    public const string RoomUpdated = "ROOM_UPDATED";
    public const string RoomDeleted = "ROOM_DELETED";

    // ── Attendance ───────────────────────────────────────────────────────────
    public const string AttendanceRecorded = "ATTENDANCE_RECORDED";
    public const string AttendanceBulk = "ATTENDANCE_BULK";

    // ── Grade ─────────────────────────────────────────────────────────────────
    public const string GradeRecorded = "GRADE_RECORDED";
    public const string GradeBulk = "GRADE_BULK";
    public const string GradeChangeRequested = "GRADE_CHANGE_REQUESTED";
    public const string GradeChangeDecided = "GRADE_CHANGE_DECIDED";

    // ── Transcript ───────────────────────────────────────────────────────────
    public const string TranscriptIssued = "TRANSCRIPT_ISSUED";
    public const string TranscriptRevoked = "TRANSCRIPT_REVOKED";

    // ── Invoice ──────────────────────────────────────────────────────────────
    public const string InvoiceCreated = "INVOICE_CREATED";
    public const string InvoiceBulk = "INVOICE_BULK";
    public const string InvoiceUpdated = "INVOICE_UPDATED";
    public const string InvoiceDeleted = "INVOICE_DELETED";

    // ── Payment ──────────────────────────────────────────────────────────────
    public const string PaymentRecorded = "PAYMENT_RECORDED";
    public const string PaymentRefunded = "PAYMENT_REFUNDED";
    public const string PaymentReconciled = "PAYMENT_RECONCILED";

    // ── Scholarship ──────────────────────────────────────────────────────────
    public const string ScholarshipCreated = "SCHOLARSHIP_CREATED";
    public const string ScholarshipUpdated = "SCHOLARSHIP_UPDATED";
    public const string ScholarshipDeleted = "SCHOLARSHIP_DELETED";
}
