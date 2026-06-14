import { Routes } from '@angular/router';
import { authGuard, publicGuard } from './core/guards/auth-guard';
import { LoginComponent } from './features/auth/login/login';
import { ShellComponent } from './features/shell/shell';
import { PlaceholderPageComponent } from './features/shared/placeholder-page/placeholder-page';

const page = (path: string, title: string): Routes[number] => ({
  path,
  component: PlaceholderPageComponent,
  data: { title },
});

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },

  {
    path: 'login',
    canActivate: [publicGuard],
    component: LoginComponent,
  },

  {
    path: 'student',
    canActivate: [authGuard],
    data: { roles: ['Student'], section: 'Student' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Student Dashboard'),
      page('courses', 'My Courses'),
      page('timetable', 'Timetable'),
      page('attendance', 'Attendance'),
      page('grades', 'Grades'),
      page('finance', 'Finance'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'faculty',
    canActivate: [authGuard],
    data: { roles: ['Faculty', 'Instructor'], section: 'Faculty' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Faculty Dashboard'),
      page('grading', 'Grading'),
      page('attendance', 'Attendance'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'registrar',
    canActivate: [authGuard],
    data: { roles: ['Registrar'], section: 'Registrar' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Registrar Dashboard'),
      page('enrollments', 'Enrollments'),
      page('students', 'Students'),
      page('timetable', 'Timetable'),
      page('courses', 'Courses'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'depthead',
    canActivate: [authGuard],
    data: { roles: ['DepartmentHead'], section: 'Department Head' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Department Dashboard'),
      page('courses', 'Courses'),
      page('workload', 'Workload'),
      page('performance', 'Performance'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'finance',
    canActivate: [authGuard],
    data: { roles: ['FinanceOfficer'], section: 'Finance' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Finance Dashboard'),
      page('invoices', 'Invoices'),
      page('scholarships', 'Scholarships'),
      page('reconciliation', 'Reconciliation'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'compliance',
    canActivate: [authGuard],
    data: { roles: ['ComplianceOfficer', 'Auditor'], section: 'Compliance' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'Compliance Dashboard'),
      page('audit', 'Audit'),
      page('reports', 'Reports'),
      page('logs', 'Logs'),
      page('notifications', 'Notifications'),
    ],
  },

  {
    path: 'sysadmin',
    canActivate: [authGuard],
    data: { roles: ['Administrator'], section: 'System Administrator' },
    component: ShellComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      page('dashboard', 'System Dashboard'),
      page('iam', 'Identity and Access'),
      page('departments', 'Departments'),
      page('config', 'Configuration'),
      page('notifications', 'Notifications'),
    ],
  },

  { path: '**', redirectTo: 'login' },
];
