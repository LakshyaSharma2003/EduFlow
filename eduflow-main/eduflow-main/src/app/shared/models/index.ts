// ─── Auth ─────────────────────────────────────────────────
export interface LoginRequest  { email: string; password: string; }
export interface OtpRequest    { email: string; otp: string; }
export interface ResendOtpRequest { email: string; }

export interface DecodedToken {
  sub: string;
  email: string;
  role: string;
  name?: string;
  exp: number;
  iat: number;
}

// ─── User ─────────────────────────────────────────────────
export interface User {
  userID: number;
  name: string;
  role: string;
  email: string;
  phone?: string;
  status: string;
  createdAt: string;
  updatedAt?: string;
}

// ─── Student ──────────────────────────────────────────────
export interface Student {
  studentID: number;
  userID: number;
  rollNumber: string;
  name: string;
  dob: string;
  gender: string;
  contactInfoJSON?: string;
  addressJSON?: string;
  departmentID: number;
  status: string;
  createdAt: string;
}

// ─── Enrollment ───────────────────────────────────────────
export interface Enrollment {
  enrollID: number;
  studentID: number;
  courseID: number;
  semester: string;
  status: string;
  enrolledAt: string;
  gradeID?: number;
  studentName?: string;
  studentRollNumber?: string;
  courseTitle?: string;
  courseCode?: string;
}

// ─── Course ───────────────────────────────────────────────
export interface Course {
  courseID: number;
  code: string;
  title: string;
  credits: number;
  departmentID: number;
  prerequisitesJSON?: string;
  syllabusURI?: string;
  status: string;
  departmentName?: string;
}

// ─── Department ───────────────────────────────────────────
export interface Department {
  deptID: number;
  departmentID?: number;
  name: string;
  code?: string;
  hod?: number;
  status?: string;
  createdAt?: string;
}

// ─── Timetable ────────────────────────────────────────────
export interface TimetableEntry {
  timetableID: number;
  courseID: number;
  facultyID: number;
  roomID: number;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  semester: string;
  status: string;
  courseTitle?: string;
  courseCode?: string;
  facultyName?: string;
  roomName?: string;
  roomBuilding?: string;
}

export interface Room {
  roomID: number;
  building: string;
  name: string;
  capacity: number;
  resourcesJSON?: string;
  status: string;
}

// ─── Attendance ───────────────────────────────────────────
export interface AttendanceRecord {
  attendanceID: number;
  studentID: number;
  courseID: number;
  date: string;
  status: 'Present' | 'Absent' | 'Excused';
  recordedBy: number;
  recordedAt: string;
  studentName?: string;
  rollNumber?: string;
}

export interface AttendanceSummary {
  courseID: number;
  courseName: string;
  courseCode: string;
  totalClasses: number;
  attended: number;
  percentage: number;
}

// ─── Grades ───────────────────────────────────────────────
export interface Grade {
  gradeID: number;
  enrollmentID: number;
  marksObtained: number;
  gradeLetter: string;
  semester: string;
  recordedByFK: number;
  recordedAt: string;
  studentName?: string;
  rollNumber?: string;
  courseName?: string;
}

export interface Transcript {
  transcriptID: number;
  studentID: number;
  gpa: number;
  issuedAt: string;
  issuedByFK: number;
  status: string;
}

// ─── Finance ──────────────────────────────────────────────
export interface Invoice {
  invoiceID: number;
  studentID: number;
  amount: number;
  currency: string;
  issuedAt: string;
  dueDate: string;
  status: string;
  invoiceURI?: string;
  studentName?: string;
}

export interface Payment {
  paymentID: number;
  invoiceID: number;
  studentID: number;
  amount: number;
  method: string;
  paidAt: string;
  status: string;
}

export interface Scholarship {
  scholarshipID: number;
  studentID: number;
  programName: string;
  amount: number;
  awardedAt: string;
  status: string;
  studentName?: string;
}

// ─── Reports ──────────────────────────────────────────────
export interface Report {
  reportID: number;
  scope: string;
  parametersJSON?: string;
  metricsJSON?: string;
  generatedBy: number;
  generatedAt: string;
  reportURI?: string;
}

export interface KPI {
  kPIID: number;
  name: string;
  definition: string;
  target: number;
  currentValue: number;
  reportingPeriod: string;
}

export interface AuditPackage {
  packageID: number;
  periodStart: string;
  periodEnd: string;
  contentsJSON?: string;
  generatedAt: string;
  packageURI?: string;
}

// ─── Notifications ────────────────────────────────────────
export interface Notification {
  notificationID: number;
  userID: number;
  entityID?: number;
  title?: string;
  message: string;
  category: string;
  severity: string;
  createdAt: string;
  readAt?: string;
  status: string;
}

export interface Task {
  taskID: number;
  title?: string;
  createdByUserID?: number;
  assignedToUserID: number;
  description: string;
  dueDate: string;
  severity: string;
  createdAt: string;
  completedAt?: string;
  status: string;
}

// ─── Audit Log ────────────────────────────────────────────
export interface AuditLog {
  auditID: number;
  userID: number;
  action: string;
  resourceType: string;
  resourceID?: number;
  details?: string;
  timestamp: string;
  userName?: string;
}