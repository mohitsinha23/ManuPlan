import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService, UserRole } from '../auth/auth.service';
import { environment } from '../../../environments/environment';

// ── Role Guard ───────────────────────────────────────────────
// Factory guard — call with the roles that may access the route, e.g. roleGuard(['Admin', 'Planner'])
export const roleGuard = (allowedRoles: UserRole[]): CanActivateFn => () => {
  const auth   = inject(AuthService); // provides the current user's role signal
  const router = inject(Router);      // provides navigation to redirect unauthorised users
  const role   = auth.role();         // reads the reactive role signal (null when logged out)

  // Admin bypasses all role checks
  if (role === environment.Roles.Admin) return true;

  if (role && allowedRoles.includes(role)) return true; // role is in the allowed list

  // Unauthorised — send the user to their own dashboard instead of a blank error
  router.navigate([dashboardForRole(role)]);
  return false; // block the route activation
};

// ── Dashboard Resolver ───────────────────────────────────────
// Resolves the correct landing page for a given role; used by the guard on redirect
export function dashboardForRole(role: UserRole | null): string {
  const map: Partial<Record<UserRole, string>> = {
    Admin:       environment.constForAuth.dashboard,
    Planner:     environment.constForAuth.planner,
    Supervisor:  environment.constForAuth.supervisor,
    Operator:    environment.constForAuth.operator,
    Quality:     environment.constForAuth.quality,
    Finance:     environment.constForAuth.finance,
    Auditor:     environment.constForAuth.auditor,
    Maintenance: environment.constForAuth.maintenance,
    Material:    environment.constForAuth.material,
  };
  return map[role ?? environment.Roles.Admin] ?? environment.constForAuth.dashboard; // fallback if null
}
