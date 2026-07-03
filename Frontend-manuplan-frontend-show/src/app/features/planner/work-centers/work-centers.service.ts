import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

export interface WorkCenterResponseDto {
  workCenterID:  string;
  name:          string;
  type:          string;           // 'Machine' | 'Assembly' | 'Paint' | 'Quality' | 'Warehouse'
  capacityUnits: number;
  shiftPattern:  any;              // already parsed JSON object from backend
  location:      string;
  status:        string;           // 'Active' | 'Inactive' | 'UnderMaintenance'
  createdAt:     string;
}

// ── Frontend view models ──────────────────────────────────────

export type WcType   = 'Machine' | 'Assembly' | 'Paint' | 'Quality' | 'Warehouse';
export type WcStatus = 'Active'  | 'Inactive' | 'UnderMaintenance';

export interface WorkCenterRow {
  wcID:          string;
  wcIDShort:     string;
  name:          string;
  type:          WcType;
  typeVariant:   'info' | 'success' | 'warning' | 'danger';
  typeIcon:      string;            // tabler icon name
  capacityUnits: number;
  shiftLabel:    string;            // human-readable summary of shift pattern
  shiftRaw:      string;            // JSON string — for form
  location:      string;
  status:        WcStatus;
  statusVariant: 'success' | 'warning' | 'danger';
  createdAt:     string;
}

export interface WcPageData {
  rows:                WorkCenterRow[];
  totalCount:          number;
  activeCount:         number;
  inactiveCount:       number;
  underMaintenanceCount: number;
}

// ── Payloads ──────────────────────────────────────────────────

export interface WcCreatePayload {
  name:            string;
  type:            number;   // 0=Machine, 1=Assembly, 2=Paint, 3=Quality, 4=Warehouse
  capacityUnits:   number;
  shiftPatternJSON: string;
  location:        string;
}

// Update omits 'type' — work center type cannot be changed after creation
export interface WcUpdatePayload {
  name:            string;
  capacityUnits:   number;
  shiftPatternJSON: string;
  location:        string;
}

export interface WcStatusPayload {
  status: number;   // 0=Active, 1=Inactive, 2=UnderMaintenance
}

// ── Service ───────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class WorkCentersService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                     // true while fetch is in flight
  readonly error   = signal<string | null>(null);      // non-null shows the error banner
  readonly data    = signal<WcPageData | null>(null);  // assembled work center page view model

  // ── Load ──────────────────────────────────────────────────
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    this.safeGet<WorkCenterResponseDto[]>(
      `${this.api.capacity}/WorkCenter/GetAll`, []
    ).subscribe({
      next: wcs => {
        this.data.set(this.assemble(wcs));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load work centers.');
        this.loading.set(false);
      },
    });
  }

  // ── CRUD ──────────────────────────────────────────────────
  create(payload: WcCreatePayload): Observable<any> {
    return this.http.post(`${this.api.capacity}/WorkCenter/Create`, payload);
  }

  update(wcID: string, payload: WcUpdatePayload): Observable<any> {
    return this.http.put(`${this.api.capacity}/WorkCenter/Update/${wcID}`, payload);
  }

  // PATCH endpoint for status-only changes (Active / Inactive / UnderMaintenance)
  updateStatus(wcID: string, payload: WcStatusPayload): Observable<any> {
    return this.http.patch(`${this.api.capacity}/WorkCenter/UpdateStatus/${wcID}`, payload);
  }

  delete(wcID: string): Observable<any> {
    return this.http.delete(`${this.api.capacity}/WorkCenter/Delete/${wcID}`);
  }

  // ── Assemble ──────────────────────────────────────────────
  private assemble(raw: WorkCenterResponseDto[]): WcPageData {
    const rows: WorkCenterRow[] = raw.map(w => {
      const type   = this.resolveType(w.type);
      const status = this.resolveStatus(w.status);

      // ShiftPattern comes as already-parsed object from backend
      // Store as JSON string for form, display as short summary
      let shiftRaw   = '{}';
      let shiftLabel = '—';
      if (w.shiftPattern) {
        try {
          shiftRaw   = JSON.stringify(w.shiftPattern);
          shiftLabel = this.buildShiftLabel(w.shiftPattern);
        } catch { /* ignore */ }
      }

      return {
        wcID:          w.workCenterID,
        wcIDShort:     w.workCenterID.replace(/-/g, '').slice(-4).toUpperCase(),
        name:          w.name,
        type,
        typeVariant:   this.typeVariant(type),
        typeIcon:      this.typeIcon(type),
        capacityUnits: w.capacityUnits,
        shiftLabel,
        shiftRaw,
        location:      w.location,
        status,
        statusVariant: this.statusVariant(status),
        createdAt:     this.timeAgo(w.createdAt),
      };
    });

    // Sort: Active first, then by name
    const statusOrder: Record<WcStatus, number> = {
      Active: 0, UnderMaintenance: 1, Inactive: 2
    };
    rows.sort((a, b) => {
      const diff = statusOrder[a.status] - statusOrder[b.status];
      return diff !== 0 ? diff : a.name.localeCompare(b.name);
    });

    return {
      rows,
      totalCount:           rows.length,
      activeCount:          rows.filter(r => r.status === 'Active').length,
      inactiveCount:        rows.filter(r => r.status === 'Inactive').length,
      underMaintenanceCount: rows.filter(r => r.status === 'UnderMaintenance').length,
    };
  }

  // Build a short human-readable label from ShiftPattern JSON
  // Common patterns: { shifts: ['Morning','Evening'], hoursPerDay: 16 }
  // or just a raw string description
  private buildShiftLabel(pattern: any): string {
    if (!pattern) return '—';
    if (typeof pattern === 'string') return pattern;

    const parts: string[] = [];
    if (pattern.shifts && Array.isArray(pattern.shifts)) {
      parts.push(pattern.shifts.join(', '));
    } else if (pattern.Shifts && Array.isArray(pattern.Shifts)) {
      parts.push(pattern.Shifts.join(', '));
    }
    if (pattern.hoursPerDay ?? pattern.HoursPerDay) { // fallback if null
      parts.push(`${pattern.hoursPerDay ?? pattern.HoursPerDay}h/day`); // fallback if null
    }
    if (pattern.daysPerWeek ?? pattern.DaysPerWeek) { // fallback if null
      parts.push(`${pattern.daysPerWeek ?? pattern.DaysPerWeek}d/week`); // fallback if null
    }
    return parts.length > 0 ? parts.join(' · ') : JSON.stringify(pattern).slice(0, 40);
  }

  // ── Helpers ───────────────────────────────────────────────
  private resolveType(t: string): WcType {
    const v = (t ?? '').toString();
    if (v === 'Assembly')  return 'Assembly';
    if (v === 'Paint')     return 'Paint';
    if (v === 'Quality')   return 'Quality';
    if (v === 'Warehouse') return 'Warehouse';
    return 'Machine';
  }

  private resolveStatus(s: string): WcStatus {
    const v = (s ?? '').toString().toLowerCase();
    if (v === 'inactive' || v === '1')          return 'Inactive';
    if (v === 'undermaintenance' || v === '2')  return 'UnderMaintenance';
    return 'Active';
  }

  private typeVariant(t: WcType): 'info' | 'success' | 'warning' | 'danger' {
    const map: Record<WcType, 'info' | 'success' | 'warning' | 'danger'> = {
      Machine:   'info',
      Assembly:  'success',
      Paint:     'warning',
      Quality:   'danger',
      Warehouse: 'info',
    };
    return map[t];
  }

  typeIcon(t: WcType): string {
    const map: Record<WcType, string> = {
      Machine:   'ti-settings-2',
      Assembly:  'ti-tools',
      Paint:     'ti-paint',
      Quality:   'ti-shield-check',
      Warehouse: 'ti-package',
    };
    return map[t];
  }

  statusVariant(s: WcStatus): 'success' | 'warning' | 'danger' {
    if (s === 'Active')           return 'success';
    if (s === 'UnderMaintenance') return 'warning';
    return 'danger';
  }

  statusLabel(s: WcStatus): string {
    if (s === 'UnderMaintenance') return 'Under Maintenance';
    return s;
  }

  private timeAgo(iso: string): string {
    if (!iso) return '—';
    const diff = Date.now() - new Date(iso).getTime();
    if (isNaN(diff) || diff < 0) return '—';
    const mins  = Math.floor(diff / 60000);
    const hours = Math.floor(mins / 60);
    const days  = Math.floor(hours / 24);
    if (days  > 0) return `${days}d ago`;
    if (hours > 0) return `${hours}h ago`;
    return `${mins}m ago`;
  }

  // Direct GET — work center API returns plain array, not wrapped
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[WorkCentersService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
