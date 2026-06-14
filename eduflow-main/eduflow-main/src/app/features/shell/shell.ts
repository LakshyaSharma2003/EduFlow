import { Component, computed, inject } from '@angular/core';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../core/services/auth/auth';
import { ThemeService } from '../../core/services/theme/theme';

type NavItem = {
  label: string;
  path: string;
};

const roleNav: Record<string, NavItem[]> = {
  student: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Courses', path: 'courses' },
    { label: 'Timetable', path: 'timetable' },
    { label: 'Attendance', path: 'attendance' },
    { label: 'Grades', path: 'grades' },
    { label: 'Finance', path: 'finance' },
    { label: 'Notifications', path: 'notifications' },
  ],
  faculty: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Grading', path: 'grading' },
    { label: 'Attendance', path: 'attendance' },
    { label: 'Notifications', path: 'notifications' },
  ],
  instructor: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Grading', path: 'grading' },
    { label: 'Attendance', path: 'attendance' },
    { label: 'Notifications', path: 'notifications' },
  ],
  registrar: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Enrollments', path: 'enrollments' },
    { label: 'Students', path: 'students' },
    { label: 'Timetable', path: 'timetable' },
    { label: 'Courses', path: 'courses' },
    { label: 'Notifications', path: 'notifications' },
  ],
  departmenthead: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Courses', path: 'courses' },
    { label: 'Workload', path: 'workload' },
    { label: 'Performance', path: 'performance' },
    { label: 'Notifications', path: 'notifications' },
  ],
  financeofficer: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Invoices', path: 'invoices' },
    { label: 'Scholarships', path: 'scholarships' },
    { label: 'Reconciliation', path: 'reconciliation' },
    { label: 'Notifications', path: 'notifications' },
  ],
  complianceofficer: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Audit', path: 'audit' },
    { label: 'Reports', path: 'reports' },
    { label: 'Logs', path: 'logs' },
    { label: 'Notifications', path: 'notifications' },
  ],
  auditor: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'Audit', path: 'audit' },
    { label: 'Reports', path: 'reports' },
    { label: 'Logs', path: 'logs' },
    { label: 'Notifications', path: 'notifications' },
  ],
  administrator: [
    { label: 'Dashboard', path: 'dashboard' },
    { label: 'IAM', path: 'iam' },
    { label: 'Departments', path: 'departments' },
    { label: 'Config', path: 'config' },
    { label: 'Notifications', path: 'notifications' },
  ],
};

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <div class="shell">
      <aside class="sidebar">
        <div class="brand">
          <span>EF</span>
          <div>
            <strong>EduFlow</strong>
            <small>{{ roleLabel() }}</small>
          </div>
        </div>

        <nav>
          @for (item of navItems(); track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">
              {{ item.label }}
            </a>
          }
        </nav>
      </aside>

      <section class="workspace">
        <header class="topbar">
          <div>
            <p>{{ sectionTitle }}</p>
            <h1>{{ currentTitle }}</h1>
          </div>
          <div class="actions">
            <button type="button" class="btn btn-outline btn-sm" (click)="theme.toggle()">
              Theme
            </button>
            <button type="button" class="btn btn-navy btn-sm" (click)="auth.logout()">
              Logout
            </button>
          </div>
        </header>

        <main class="content">
          <router-outlet />
        </main>
      </section>
    </div>
  `,
  styles: [`
    .shell {
      min-height: 100vh;
      display: grid;
      grid-template-columns: 250px minmax(0, 1fr);
      background: var(--page-bg);
    }

    .sidebar {
      background: var(--navy);
      color: white;
      padding: 20px;
    }

    .brand {
      display: flex;
      align-items: center;
      gap: 12px;
      margin-bottom: 28px;
    }

    .brand span {
      width: 40px;
      height: 40px;
      border-radius: 8px;
      display: grid;
      place-items: center;
      background: var(--teal);
      font-weight: 800;
    }

    .brand strong,
    .brand small {
      display: block;
    }

    .brand small {
      margin-top: 2px;
      color: rgba(255,255,255,.6);
      font-size: 11px;
    }

    nav {
      display: grid;
      gap: 6px;
    }

    nav a {
      color: rgba(255,255,255,.72);
      text-decoration: none;
      padding: 10px 12px;
      border-radius: 8px;
      font-weight: 600;
    }

    nav a:hover,
    nav a.active {
      color: white;
      background: rgba(255,255,255,.1);
    }

    .workspace {
      min-width: 0;
      display: flex;
      flex-direction: column;
    }

    .topbar {
      min-height: 76px;
      background: var(--topbar-bg);
      border-bottom: 1px solid var(--border2);
      padding: 16px 24px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 16px;
    }

    .topbar p {
      margin: 0 0 2px;
      color: var(--text3);
      font-size: 12px;
      font-weight: 700;
      text-transform: uppercase;
    }

    .topbar h1 {
      margin: 0;
      color: var(--text);
      font-size: 22px;
      line-height: 1.2;
      letter-spacing: 0;
    }

    .actions {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
      justify-content: flex-end;
    }

    .content {
      padding: 24px;
    }

    @media (max-width: 780px) {
      .shell {
        grid-template-columns: 1fr;
      }

      .sidebar {
        position: static;
      }
    }
  `],
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  currentTitle = 'Dashboard';
  sectionTitle = this.route.snapshot.data['section'] ?? 'Workspace';

  readonly roleLabel = computed(() => this.auth.role() ?? 'User');
  readonly navItems = computed(() => roleNav[(this.auth.role() ?? '').toLowerCase()] ?? []);

  constructor() {
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe(() => {
        this.currentTitle = this.route.firstChild?.snapshot.data['title'] ?? 'Dashboard';
      });
  }
}
