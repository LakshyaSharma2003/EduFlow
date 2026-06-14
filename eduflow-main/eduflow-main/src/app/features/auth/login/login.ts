import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth/auth';

type DemoRole = {
  label: string;
  role: string;
  email: string;
};

@Component({
  selector: 'app-login',
  standalone: true,
  template: `
    <main class="login-page">
      <section class="login-panel">
        <p class="eyebrow">EduFlow</p>
        <h1>Campus operations, in one place.</h1>
        <p class="intro">
          Choose a demo role to enter the Angular shell. Connect the IdentityService
          login API when the backend is running.
        </p>

        <div class="role-grid">
          @for (role of roles; track role.role) {
            <button type="button" class="role-button" (click)="login(role)">
              <span>{{ role.label }}</span>
              <small>{{ role.email }}</small>
            </button>
          }
        </div>
      </section>
    </main>
  `,
  styles: [`
    .login-page {
      min-height: 100vh;
      display: grid;
      place-items: center;
      padding: 32px;
      background: var(--page-bg);
    }

    .login-panel {
      width: min(760px, 100%);
      background: var(--card-bg);
      border: 1px solid var(--border2);
      border-radius: 14px;
      padding: 32px;
      box-shadow: var(--shadow);
    }

    .eyebrow {
      margin: 0 0 8px;
      color: var(--teal);
      font-size: 12px;
      font-weight: 700;
      letter-spacing: .08em;
      text-transform: uppercase;
    }

    h1 {
      margin: 0;
      color: var(--text);
      font-size: 30px;
      line-height: 1.15;
      font-weight: 700;
      letter-spacing: 0;
    }

    .intro {
      margin: 10px 0 24px;
      max-width: 580px;
      color: var(--text2);
    }

    .role-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 12px;
    }

    .role-button {
      min-height: 76px;
      border: 1px solid var(--border);
      border-radius: 8px;
      background: var(--cream);
      color: var(--text);
      text-align: left;
      padding: 14px;
      cursor: pointer;
      transition: border-color .15s, background .15s, transform .15s;
    }

    .role-button:hover {
      border-color: var(--teal);
      background: var(--teal3);
      transform: translateY(-1px);
    }

    .role-button span {
      display: block;
      font-weight: 700;
      margin-bottom: 4px;
    }

    .role-button small {
      color: var(--text2);
    }
  `],
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  readonly roles: DemoRole[] = [
    { label: 'Student', role: 'Student', email: 'student@eduflow.test' },
    { label: 'Faculty', role: 'Faculty', email: 'faculty@eduflow.test' },
    { label: 'Registrar', role: 'Registrar', email: 'registrar@eduflow.test' },
    { label: 'Department Head', role: 'DepartmentHead', email: 'depthead@eduflow.test' },
    { label: 'Finance Officer', role: 'FinanceOfficer', email: 'finance@eduflow.test' },
    { label: 'Compliance Officer', role: 'ComplianceOfficer', email: 'compliance@eduflow.test' },
    { label: 'System Administrator', role: 'Administrator', email: 'admin@eduflow.test' },
  ];

  login(role: DemoRole): void {
    this.auth.setSession(this.createDemoToken(role));
    this.router.navigateByUrl(this.auth.getRoleDashboard());
  }

  private createDemoToken(role: DemoRole): string {
    const header = this.base64Url({ alg: 'none', typ: 'JWT' });
    const payload = this.base64Url({
      sub: '1',
      email: role.email,
      role: role.role,
      name: role.label,
      exp: Math.floor(Date.now() / 1000) + 3600,
      iat: Math.floor(Date.now() / 1000),
    });

    return `${header}.${payload}.demo`;
  }

  private base64Url(value: unknown): string {
    return btoa(JSON.stringify(value))
      .replace(/\+/g, '-')
      .replace(/\//g, '_')
      .replace(/=+$/g, '');
  }
}
