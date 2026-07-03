
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';

// Maps to the string-literal union of badge color constants from environment config
export type PillVariant = typeof environment.iamService.success | typeof environment.iamService.danger | typeof environment.iamService.warning | typeof environment.iamService.info;

// ── DTOs ──────────────────────────────────────────────────────────

// Shape of a user record as returned by the IAM API
export interface UserRow {
  userId:    string;
  name:      string;
  email:     string;
  role:      string;
  status:    string;
  createdAt: string;
}

// Shape of a single audit log entry — resourceID links to the affected record
export interface AuditEntry {
  auditId:      string;
  userId:       string | null; // null for system-initiated actions
  action:       string;
  resourceType: string;
  resourceID:   string;
  detailsJSON:  string;
  timestamp:    string;
}

@Injectable({ providedIn: 'root' })
export class IamService {
  private readonly http = inject(HttpClient);          // provides HTTP methods for API calls
  private readonly base = environment.api.iam;         // base URL for IAM endpoints
  private readonly constants = environment.iamService; // status strings, badge colors, URL segments

  // ── User CRUD ─────────────────────────────────────────────────────

  // Extracts the data array from the API envelope; returns [] on missing data
  getUsers(): Observable<UserRow[]> {
    return this.http
      .get<any>(`${this.base}${this.constants.all}`)
      .pipe(map(res => res?.data ?? [])); // fallback if null
  }

  updateUserStatus(userId: string, status: string): Observable<any> {
    return this.http.patch(`${this.base}${this.constants.status}/${userId}`, { status });
  }

  updateUserRole(userId: string, role: string): Observable<any> {
    return this.http.patch(`${this.base}${this.constants.role}/${userId}`, { role });
  }

  deleteUser(userId: string): Observable<any> {
    return this.http.delete(`${this.base}${this.constants.delete}/${userId}`);
  }

  createUser(data: { name: string; email: string; password: string; role: string }): Observable<any> {
    return this.http.post(`${this.base}${this.constants.post}`, data);
  }

  updateUser(userId: string, data: { name: string; email: string; role: string }): Observable<any> {
    return this.http.put(`${this.base}${this.constants.update}/${userId}`, data);
  }

  /** Admin-only: reset any user's password */
  adminResetPassword(userId: string, newPassword: string): Observable<any> {
    return this.http.patch(`${this.base}${this.constants.adminResetPassword}/${userId}`, { newPassword });
  }

  // ── Audit Logs ────────────────────────────────────────────────────

  getAuditLogs(): Observable<AuditEntry[]> {
    return this.http
      .get<any>(`${this.base}${this.constants.auditlogs}`)
      .pipe(map(res => res?.data ?? [])); // fallback if null
  }

  // ── Display Helpers ───────────────────────────────────────────────

  // Produces up to 2-character uppercase initials; handles single-word names
  initials(name: string): string {
    if (!name) return '??';
    return name.includes(' ')
      ? name.split(' ').map(p => p[0]).join('').toUpperCase().substring(0, 2)
      : name.substring(0, 2).toUpperCase();
  }

  // Returns a pill color variant based on account status for the user table
  statusVariant(status: string): PillVariant {
    if (status === this.constants.active)    return this.constants.success;
    if (status === this.constants.suspended) return this.constants.danger;
    return this.constants.info;
  }

  // Enforces: min 8 chars, 1 uppercase, 1 lowercase, 1 digit, 1 special character
  validatePassword(password: string): boolean {
    const regex = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$/;
    return password.length >= 8 && regex.test(password);
  }

  // Maps known audit action strings to badge colors; unlisted actions fall back to gray
  actionColor(action: string): typeof environment.iamService.purple | typeof environment.iamService.green | typeof environment.iamService.yellow | typeof environment.iamService.red | typeof environment.iamService.gray {
    const map: Record<string, typeof environment.iamService.purple | typeof environment.iamService.green | typeof environment.iamService.yellow | typeof environment.iamService.red | typeof environment.iamService.gray> = {
      Login: this.constants.purple, Logout: this.constants.gray, Created: this.constants.green,
      Updated: this.constants.yellow, Deleted: this.constants.red,
      StatusChanged: this.constants.purple, RoleChanged: this.constants.purple, PasswordChanged: this.constants.yellow,
    };
    return map[action] ?? this.constants.gray; // fallback if null
  }

  // Converts an ISO timestamp to a human-readable relative string (e.g. "3h ago")
  formatRelativeTime(ts: string): string {
    try {
      const diff = Date.now() - new Date(ts).getTime();
      const mins = Math.floor(diff / 60000);
      if (mins < 1)  return this.constants.justnow;
      if (mins < 60) return `${mins}m ago`;
      const hrs = Math.floor(mins / 60);
      if (hrs < 24)  return `${hrs}h ago`;
      return `${Math.floor(hrs / 24)}d ago`;
    } catch { return '—'; }
  }

  // Parses the JSON details blob into a readable "key: value · key: value" string
  prettifyDetails(json: string): string {
    if (!json) return '';
    try {
      const obj = typeof json === this.constants.str ? JSON.parse(json) : json;
      return Object.entries(obj).map(([k, v]) => `${k}: ${v}`).join(' · ');
    } catch { return json; }
  }
}
