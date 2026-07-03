import { Injectable, signal, computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap, map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { NotificationService } from '../notifications/notification.service';
import { TaskService } from '../tasks/task.service';

// ── Types ────────────────────────────────────────────────────
// Union type of every valid role string in the system
export type UserRole =
  | typeof environment.Roles.Admin   | typeof environment.Roles.Planner | typeof environment.Roles.Supervisor | typeof environment.Roles.Operator
  | typeof environment.Roles.Quality | typeof environment.Roles.Material| typeof environment.Roles.Buyer      | typeof environment.Roles.Finance
  | typeof environment.Roles.Auditor | typeof environment.Roles.Maintenance;

// Shape of the user object stored in memory and localStorage
export interface AuthUser {
  userId:   string;
  name:     string;
  email:    string;
  role:     UserRole;
  initials: string;
  token:    string;
}

interface LoginResponse {
  data:    { token: string };
  message: string;
}

// Discriminates between a completed login and an OTP challenge
export type LoginStep   = typeof environment.constForAuth.otpRequired | typeof environment.constForAuth.success;
export interface LoginResult { step: LoginStep; }

// ── Storage / Claim shortcuts ────────────────────────────────
/* localStorage key and JWT claim URI shortcuts */
const STORAGE_KEY = environment.constForAuth.key;

const CLAIM_USER_ID = environment.claims.userId; // WS-Federation nameidentifier claim
const CLAIM_EMAIL   = environment.claims.email;  // WS-Federation emailaddress claim
const CLAIM_ROLE    = environment.claims.role;   // WS-Federation role claim

// ── Service ──────────────────────────────────────────────────
// Singleton service — provides reactive auth state and login/logout logic
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http      = inject(HttpClient);          // Angular HTTP client for API calls
  private readonly router    = inject(Router);              // Angular router for navigation
  private readonly notifSvc  = inject(NotificationService); // manages notification polling
  private readonly taskSvc   = inject(TaskService);         // manages task polling
  private readonly constants = environment.constForAuth;
  private readonly api       = `${environment.api.iam}/auth`; // IAM auth endpoint base URL

  // ── Reactive State ───────────────────────────────────────────
  // Initialise from storage so the user stays logged in across page refreshes
  private readonly currentUser = signal<AuthUser | null>(this.loadFromStorage());

  constructor() {
    // Resume background polling if a valid session already exists on load
    if (this.currentUser() !== null) {
      this.notifSvc.startPolling();
      this.taskSvc.startPolling();
    }
  }

  // Public reactive state — components read these, never the private signal
  readonly user       = this.currentUser.asReadonly(); // read-only view of the current user
  readonly isLoggedIn = computed(() => this.currentUser() !== null); // true when session exists
  readonly role       = computed(() => this.currentUser()?.role ?? null); // safe navigation if null; fallback if null

  // ── Login ────────────────────────────────────────────────────
  // Posts credentials; on success decodes the JWT, persists the user, and redirects
  login(email: string, password: string) {
    return this.http.post<LoginResponse>(`${this.api}/login`, { email, password }).pipe(
      tap(res => {
        const token = res.data.token;
        // OTP_SENT means the server wants a second factor — don't persist yet
        if (token === this.constants.otpSent) return;
        const decoded = this.decodeJwt(token);
        const baseUser: AuthUser = {
          userId:   decoded[CLAIM_USER_ID],
          email:    decoded[CLAIM_EMAIL],
          role:     decoded[CLAIM_ROLE] as UserRole,
          name:     decoded[CLAIM_EMAIL], // placeholder until hydrateName resolves the real name
          initials: this.initialsFrom(decoded[CLAIM_EMAIL]),
          token,
        };
        this.persist(baseUser);
        // Fetch the display name asynchronously — email is used as a placeholder until then
        this.hydrateName(baseUser);
        this.notifSvc.startPolling();
        this.taskSvc.startPolling();
        this.router.navigate([this.dashboardForRole(decoded[CLAIM_ROLE] as UserRole)]);
      }),

      // Normalises the response so callers only need to check result.step
      map(res => ({
        step: res.data.token === this.constants.otpSent ? this.constants.otpRequired : this.constants.success,
      } as LoginResult))
    );
  }

  // ── OTP Verification ─────────────────────────────────────────
  // Submits the OTP code after the initial login challenge
  verifyOtp(email: string, otp: string)
  {
    return this.http.post<LoginResponse>(`${this.api}/verify-otp`,{email,otp}).pipe(
      tap(res => {
        const token = res.data.token;

        const decoded = this.decodeJwt(token);

        const baseUser: AuthUser = {
          userId: decoded[CLAIM_USER_ID],
          email: decoded[CLAIM_EMAIL],
          role: decoded[CLAIM_ROLE] as UserRole,
          name: decoded[CLAIM_EMAIL], // placeholder until hydrateName resolves the real name
          initials: this.initialsFrom(decoded[CLAIM_EMAIL]),
          token,
        };
        this.persist(baseUser);
        this.hydrateName(baseUser);
        this.notifSvc.startPolling();
        this.taskSvc.startPolling();
        this.router.navigate([this.dashboardForRole(decoded[CLAIM_ROLE] as UserRole)]);
      })
    );
  }

  // ── Helpers ──────────────────────────────────────────────────
  // Maps each role to its designated landing page path
  private dashboardForRole(role: UserRole): string {
    const map: Partial<Record<UserRole, string>> = {
      Admin:       this.constants.dashboard,
      Planner:     this.constants.planner,
      Supervisor:  this.constants.supervisor,
      Operator:    this.constants.operator,
      Quality:     this.constants.quality,
      Finance:     this.constants.finance,
      Auditor:     this.constants.auditor,
      Maintenance: this.constants.maintenance,
      Material:    this.constants.material,
    };
    return map[role] ?? this.constants.dashboard; // fallback if null
  }

  // Calls the backend logout endpoint then clears local state regardless of outcome
  logout(): void {
    this.http.post(`${this.api}/logout`, {}).subscribe({
      complete: () => this.clearAndRedirect(),
      error:    () => this.clearAndRedirect(), // clear even if the server call fails
    });
  }

  // Used by the interceptor to attach the token to outgoing requests
  getToken(): string | null {
    return this.currentUser()?.token ?? null; // safe navigation if null; fallback if null
  }

  // Fetches the full user profile to replace the email placeholder with a real name
  private hydrateName(base: AuthUser): void {
    this.http
      .get<any>(`${environment.api.iam}/users/details/${base.userId}`, {
        headers: { Authorization: `Bearer ${base.token}` },
      })
      .subscribe({
        next: res => {
          const name = res?.data?.name; // safe navigation if null
          if (name) {
            this.persist({ ...base, name, initials: this.initialsFrom(name) });
          }
        },
      });
  }

  // Stops polling, wipes the signal and storage, then sends to login
  private clearAndRedirect(): void {
    this.notifSvc.stopPolling();
    this.taskSvc.stopPolling();
    this.currentUser.set(null);
    localStorage.removeItem(STORAGE_KEY);
    this.router.navigate([this.constants.login]);
  }

  // Keeps the signal and localStorage in sync
  private persist(user: AuthUser): void {
    this.currentUser.set(user);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
  }

  // Restores session on page load; evicts the stored user if the token has expired
  private loadFromStorage(): AuthUser | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const user: AuthUser = JSON.parse(raw);
      if (user?.token && this.isTokenExpired(user.token)) { // safe navigation if null
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return user;
    } catch {
      return null;
    }
  }

  // Decodes the JWT payload — handles URL-safe Base64 before parsing
  private decodeJwt(token: string): any {
    const payload = token.split('.')[1]; // JWT is three Base64 segments separated by dots
    return JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/'))); // URL-safe → standard Base64
  }

  // Compares the token's exp claim (seconds) against the current timestamp (ms)
  private isTokenExpired(token: string): boolean {
    try {
      const exp = this.decodeJwt(token)['exp'];
      return exp ? Date.now() >= exp * 1000 : false; // exp is in seconds; Date.now() is ms
    } catch {
      return true; // treat unreadable token as expired
    }
  }

  // Derives up to 2 uppercase initials from a name or email string
  private initialsFrom(source: string): string {
    if (!source) return '??';
    if (source.includes(' ')) {
      // Split on spaces, take first char of each word, uppercase, limit to 2 chars
      return source.split(' ').map(p => p[0]).join('').toUpperCase().substring(0, 2);
    }
    return source.substring(0, 2).toUpperCase(); // for emails use first 2 characters
  }
}
