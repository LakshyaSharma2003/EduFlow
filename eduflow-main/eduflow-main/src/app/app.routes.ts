import { Routes } from '@angular/router';
import { authGuard, publicGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },

  {
    path: 'login',
    canActivate: [publicGuard],
    loadComponent: () => import('./features/auth/login/login').then(m => m.LoginComponent)
  },

  // ── Student ─────────────────────────────────────────────
  {
    path: 'student', canActivate: [authGuard], data: { roles: ['Student'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/student/dashboard/student-dashboard').then(m => m.StudentDashboardComponent) },
      { path: 'courses',       loadComponent: () => import('./features/student/courses/student-courses').then(m => m.StudentCoursesComponent) },
      { path: 'timetable',     loadComponent: () => import('./features/student/timetable/student-timetable').then(m => m.StudentTimetableComponent) },
      { path: 'attendance',    loadComponent: () => import('./features/student/attendance/student-attendance').then(m => m.StudentAttendanceComponent) },
      { path: 'grades',        loadComponent: () => import('./features/student/grades/student-grades').then(m => m.StudentGradesComponent) },
      { path: 'finance',       loadComponent: () => import('./features/student/finance/student-finance').then(m => m.StudentFinanceComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── Faculty ─────────────────────────────────────────────
  {
    path: 'faculty', canActivate: [authGuard], data: { roles: ['Faculty', 'Instructor'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/faculty/dashboard/faculty-dashboard').then(m => m.FacultyDashboardComponent) },
      { path: 'grading',       loadComponent: () => import('./features/faculty/grading/faculty-grading').then(m => m.FacultyGradingComponent) },
      { path: 'attendance',    loadComponent: () => import('./features/faculty/attendance/faculty-attendance').then(m => m.FacultyAttendanceComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── Registrar ───────────────────────────────────────────
  {
    path: 'registrar', canActivate: [authGuard], data: { roles: ['Registrar'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/registrar/dashboard/registrar-dashboard').then(m => m.RegistrarDashboardComponent) },
      { path: 'enrollments',   loadComponent: () => import('./features/registrar/enrollments/registrar-enrollments').then(m => m.RegistrarEnrollmentsComponent) },
      { path: 'students',      loadComponent: () => import('./features/registrar/students/registrar-students').then(m => m.RegistrarStudentsComponent) },
      { path: 'timetable',     loadComponent: () => import('./features/admin/timetable/admin-timetable').then(m => m.AdminTimetableComponent) },
      { path: 'courses',       loadComponent: () => import('./features/depthead/courses/depthead-courses').then(m => m.DeptHeadCoursesComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── Department Head ─────────────────────────────────────
  {
    path: 'depthead', canActivate: [authGuard], data: { roles: ['DepartmentHead'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/depthead/dashboard/depthead-dashboard').then(m => m.DeptHeadDashboardComponent) },
      { path: 'courses',       loadComponent: () => import('./features/depthead/courses/depthead-courses').then(m => m.DeptHeadCoursesComponent) },
      { path: 'workload',      loadComponent: () => import('./features/depthead/workload/depthead-workload').then(m => m.DeptHeadWorkloadComponent) },
      { path: 'performance',   loadComponent: () => import('./features/admin/reports/admin-reports').then(m => m.AdminReportsComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── Finance Officer ─────────────────────────────────────
  {
    path: 'finance', canActivate: [authGuard], data: { roles: ['FinanceOfficer'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',      loadComponent: () => import('./features/finance/dashboard/finance-dashboard').then(m => m.FinanceDashboardComponent) },
      { path: 'invoices',       loadComponent: () => import('./features/admin/finance/admin-finance').then(m => m.AdminFinanceComponent) },
      { path: 'scholarships',   loadComponent: () => import('./features/admin/finance/admin-finance').then(m => m.AdminFinanceComponent) },
      { path: 'reconciliation', loadComponent: () => import('./features/finance/reconciliation/finance-reconciliation').then(m => m.FinanceReconciliationComponent) },
      { path: 'notifications',  loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── Compliance ──────────────────────────────────────────
  {
    path: 'compliance', canActivate: [authGuard], data: { roles: ['ComplianceOfficer', 'Auditor'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/compliance/dashboard/compliance-dashboard').then(m => m.ComplianceDashboardComponent) },
      { path: 'audit',         loadComponent: () => import('./features/admin/audit/admin-audit').then(m => m.AdminAuditComponent) },
      { path: 'reports',       loadComponent: () => import('./features/admin/reports/admin-reports').then(m => m.AdminReportsComponent) },
      { path: 'logs',          loadComponent: () => import('./features/compliance/logs/compliance-logs').then(m => m.ComplianceLogsComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  // ── System Administrator ────────────────────────────────
  {
    path: 'sysadmin', canActivate: [authGuard], data: { roles: ['Administrator'] },
    loadComponent: () => import('./features/shell/shell').then(m => m.ShellComponent),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',     loadComponent: () => import('./features/sysadmin/dashboard/sysadmin-dashboard').then(m => m.SysAdminDashboardComponent) },
      { path: 'iam',           loadComponent: () => import('./features/admin/iam/admin-iam').then(m => m.AdminIamComponent) },
      { path: 'departments',   loadComponent: () => import('./features/sysadmin/departments/sysadmin-departments').then(m => m.SysAdminDepartmentsComponent) },
      { path: 'config',        loadComponent: () => import('./features/sysadmin/dashboard/sysadmin-dashboard').then(m => m.SysAdminDashboardComponent) },
      { path: 'notifications', loadComponent: () => import('./features/shared/notifications/notifications').then(m => m.NotificationsComponent) },
    ]
  },

  { path: '**', redirectTo: 'login' }
];