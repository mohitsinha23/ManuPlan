import { HttpInterceptorFn } from '@angular/common/http';
import { environment } from '../../../environments/environment';

// ── Auth Interceptor ─────────────────────────────────────────
// Attaches the JWT Bearer token to every outgoing HTTP request
const STORAGE_KEY = environment.constForAuth.key; // localStorage key where the session is stored

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  let token: string | null = null;
  try {
    // Read directly from storage so this interceptor stays stateless (no AuthService injection)
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) token = JSON.parse(raw)?.token ?? null; // safe navigation if null; fallback if null
  } catch {
    token = null; // treat any parse error as "no token"
  }

  // Skip header injection if no token is available (e.g. login request)
  if (!token) return next(req);

  // Clone the request — HTTP requests are immutable in Angular
  return next(
    req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
  );
};
