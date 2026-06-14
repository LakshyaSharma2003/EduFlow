import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth/auth';

export const authGuard: CanActivateFn = (route, state) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) {
    router.navigate(['/login'], { queryParams: { returnUrl: state.url } });
    return false;
  }

  const allowed: string[] = route.data?.['roles'] ?? [];
  if (allowed.length > 0) {
    const role = (auth.role() ?? '').toLowerCase();
    const ok   = allowed.some(r => r.toLowerCase() === role);
    if (!ok) {
      router.navigate([auth.getRoleDashboard()]);
      return false;
    }
  }
  return true;
};

export const publicGuard: CanActivateFn = () => {
  const auth   = inject(AuthService);
  const router = inject(Router);
  if (auth.isLoggedIn()) {
    router.navigate([auth.getRoleDashboard()]);
    return false;
  }
  return true;
};