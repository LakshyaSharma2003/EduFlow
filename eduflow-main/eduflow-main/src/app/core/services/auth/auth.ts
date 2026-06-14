import { Injectable, signal, computed, inject } from '@angular/core';
import { Router } from '@angular/router';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private router = inject(Router);

  private _token  = signal<string | null>(localStorage.getItem('eduflow_token'));
  private _role   = signal<string | null>(localStorage.getItem('eduflow_role'));
  private _name   = signal<string | null>(localStorage.getItem('eduflow_name'));
  private _userId = signal<number | null>(Number(localStorage.getItem('eduflow_uid')) || null);
  private _email  = signal<string | null>(localStorage.getItem('eduflow_email'));

  readonly token      = this._token.asReadonly();
  readonly role       = this._role.asReadonly();
  readonly name       = this._name.asReadonly();
  readonly userId     = this._userId.asReadonly();
  readonly email      = this._email.asReadonly();
  readonly isLoggedIn = computed(() => !!this._token());

  setSession(token: string): void {
    const decoded = this.decode(token);
    const role  = decoded?.role  ?? '';
    const name  = decoded?.name  ?? '';
    const uid   = decoded?.sub   ? +decoded.sub : 0;
    const email = decoded?.email ?? '';

    localStorage.setItem('eduflow_token', token);
    localStorage.setItem('eduflow_role',  role);
    localStorage.setItem('eduflow_name',  name);
    localStorage.setItem('eduflow_uid',   String(uid));
    localStorage.setItem('eduflow_email', email);

    this._token.set(token);
    this._role.set(role);
    this._name.set(name);
    this._userId.set(uid);
    this._email.set(email);
  }

  logout(): void {
    ['eduflow_token','eduflow_role','eduflow_name','eduflow_uid','eduflow_email']
      .forEach(k => localStorage.removeItem(k));
    this._token.set(null);
    this._role.set(null);
    this._name.set(null);
    this._userId.set(null);
    this._email.set(null);
    this.router.navigate(['/login']);
  }

  getInitials(): string {
    const n = this._name() ?? '';
    return n.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2) || '??';
  }

  getRoleDashboard(): string {
    const r = (this._role() ?? '').toLowerCase();
    if (r === 'student')                              return '/student/dashboard';
    if (r === 'faculty' || r === 'instructor')        return '/faculty/dashboard';
    if (r === 'registrar')                            return '/registrar/dashboard';
    if (r === 'departmenthead')                       return '/depthead/dashboard';
    if (r === 'financeofficer')                       return '/finance/dashboard';
    if (r === 'complianceofficer' || r === 'auditor') return '/compliance/dashboard';
    if (r === 'administrator')                        return '/sysadmin/dashboard';
    return '/login';
  }

  private decode(token: string): any {
    try {
      const payload = token.split('.')[1];
      return JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')));
    } catch { return null; }
  }
}