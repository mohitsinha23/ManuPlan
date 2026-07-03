import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { environment } from '../../../environments/environment';

// ── Auth Guard ───────────────────────────────────────────────
// Blocks unauthenticated access — redirects to login if no valid session exists
export const authGuard: CanActivateFn = () => {
  const auth   = inject(AuthService); // provides reactive login state and token
  const router = inject(Router);      // provides navigation to redirect unauthenticated users

  if (auth.isLoggedIn()) return true; // allow through if a valid session exists

  router.navigate([environment.constForAuth.login]); // send to login page
  return false; // block the route activation
};
