import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, forkJoin, of, catchError, map } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ────────────────────────────────────────────────

interface WorkCenterDto {
  workCenterID:  string;
  name:          string;
  type:          string;
  capacityUnits: number;
  shiftPattern:  any;
  location:      string;
  status:        string;
}

interface WorkOperationDto {
  opID:         string;
  woid:         string;
  opSeq:        number;
  workCenterID: string;
  status:       string;
}

interface WorkOrderDto {
  woid:       string;
  operations: WorkOperationDto[];
}

// ── View models ──────────────────────────────────────────────────

// LoadStatus reflects how busy a work center is relative to its active operations
export type LoadStatus = 'overloaded' | 'optimal' | 'idle' | 'offline';

export interface ResourceRow {
  wcID:           string;
  wcIDShort:      string;
  name:           string;
  type:           string;
  typeVariant:    'info' | 'success' | 'warning' | 'danger';
  location:       string;
  status:         string;
  statusVariant:  'success' | 'warning' | 'danger';
  capacityUnits:  number;
  shiftLabel:     string;
  totalOps:       number;
  activeOps:      number;       // pending + inprogress
  completedOps:   number;
  utilizationPct: number;
  loadStatus:     LoadStatus;
  woCount:        number;       // distinct work orders on this WC
}

export interface ResourceAllocationKpis {
  totalCenters:    number;
  activeCenters:   number;
  offlineCenters:  number;
  totalActiveOps:  number;
}

export interface ResourceAllocationData {
  kpis: ResourceAllocationKpis;
  rows: ResourceRow[];
}

@Injectable({ providedIn: 'root' })
export class ResourceAllocationService {
  private readonly http = inject(HttpClient);          // makes HTTP requests
  private readonly api  = environment.api;             // base API URL config

  // forkJoin fetches work centers and work orders in parallel before assembling the view
  load(): Observable<ResourceAllocationData> {
    return forkJoin({
      centers: this.safeGet<WorkCenterDto[]>(`${this.api.capacity}/WorkCenter/GetAll`, []),
      orders:  this.safeGet<WorkOrderDto[]>(`${this.api.work}/WorkOrder/GetAll`, []),
    }).pipe(
      map(({ centers, orders }) => this.assemble(centers, orders))
    );
  }

  // ── Assembly ─────────────────────────────────────────────────

  private assemble(rawCenters: WorkCenterDto[], rawOrders: WorkOrderDto[]): ResourceAllocationData {
    const centers = Array.isArray(rawCenters) ? rawCenters : [];
    const orders  = Array.isArray(rawOrders)  ? rawOrders  : [];

    // Flatten all operations and group by workCenterID
    const allOps = orders.flatMap(wo =>
      (Array.isArray(wo.operations) ? wo.operations : []).map(op => ({
        ...op, woid: wo.woid,
      }))
    );

    // Build per-WC stats: total ops, active (pending + in-progress), done, and distinct WOs
    interface WcStats { total: number; active: number; done: number; woids: Set<string>; }
    const wcStats = new Map<string, WcStats>();

    allOps.forEach(op => {
      const key = (op.workCenterID ?? '').toLowerCase(); // safe navigation if null
      if (!key) return;
      const s = (op.status ?? '').toLowerCase();         // safe navigation if null
      const existing = wcStats.get(key) ?? { total: 0, active: 0, done: 0, woids: new Set<string>() };
      existing.total++;
      if (s === 'pending' || s === 'inprogress') existing.active++;
      if (s === 'completed') existing.done++;
      existing.woids.add(op.woid);
      wcStats.set(key, existing);
    });

    // Map each work center to a ResourceRow
    const rows: ResourceRow[] = centers.map(wc => {
      const key    = wc.workCenterID.toLowerCase();
      const stats  = wcStats.get(key) ?? { total: 0, active: 0, done: 0, woids: new Set<string>() };
      // utilizationPct = active ops / total ops — indicates how loaded the WC is
      const utilPct = stats.total > 0 ? Math.round((stats.active / stats.total) * 100) : 0;
      const status  = this.resolveStatus(wc.status);

      return {
        wcID:          wc.workCenterID,
        wcIDShort:     wc.workCenterID.replace(/-/g, '').slice(-4).toUpperCase(), // last 4 chars of GUID
        name:          wc.name,
        type:          this.resolveType(wc.type),
        typeVariant:   this.typeVariant(this.resolveType(wc.type)),
        location:      wc.location ?? '—',  // fallback if null
        status,
        statusVariant: this.statusVariant(status),
        capacityUnits: wc.capacityUnits,
        shiftLabel:    this.buildShiftLabel(wc.shiftPattern),
        totalOps:      stats.total,
        activeOps:     stats.active,
        completedOps:  stats.done,
        utilizationPct: utilPct,
        loadStatus:    this.loadStatus(status, utilPct),
        woCount:       stats.woids.size,
      };
    }).sort((a, b) => b.utilizationPct - a.utilizationPct); // busiest first

    // KPIs
    const kpis: ResourceAllocationKpis = {
      totalCenters:   rows.length,
      activeCenters:  rows.filter(r => r.status === 'Active').length,
      offlineCenters: rows.filter(r => r.status !== 'Active').length,
      totalActiveOps: rows.reduce((s, r) => s + r.activeOps, 0),
    };

    return { kpis, rows };
  }

  // ── Helpers ──────────────────────────────────────────────────

  // Thresholds: >= 80% utilization = overloaded, >= 30% = optimal, < 30% = idle
  private loadStatus(status: string, pct: number): LoadStatus {
    if (status !== 'Active') return 'offline';
    if (pct >= 80) return 'overloaded';
    if (pct >= 30) return 'optimal';
    return 'idle';
  }

  private resolveType(t: string): string {
    const v = (t ?? '').toString(); // safe navigation if null
    if (['Assembly', 'Paint', 'Quality', 'Warehouse'].includes(v)) return v;
    return 'Machine';
  }

  // Maps backend enum values (numeric or string) to canonical status strings
  private resolveStatus(s: string): string {
    const v = (s ?? '').toLowerCase(); // safe navigation if null
    if (v === 'inactive' || v === '1')         return 'Inactive';
    if (v === 'undermaintenance' || v === '2') return 'UnderMaintenance';
    return 'Active';
  }

  private typeVariant(t: string): 'info' | 'success' | 'warning' | 'danger' {
    const map: Record<string, 'info' | 'success' | 'warning' | 'danger'> = {
      Machine: 'info', Assembly: 'success', Paint: 'warning',
      Quality: 'danger', Warehouse: 'info',
    };
    return map[t] ?? 'info'; // fallback if null
  }

  private statusVariant(s: string): 'success' | 'warning' | 'danger' {
    if (s === 'Active')           return 'success';
    if (s === 'UnderMaintenance') return 'warning';
    return 'danger';
  }

  // Parses shiftPattern JSON (if present) into a readable label like "Day + Night · 16h/day"
  private buildShiftLabel(pattern: any): string {
    if (!pattern) return '—';
    if (typeof pattern === 'string') return pattern;
    const parts: string[] = [];
    const shifts = pattern.shifts ?? pattern.Shifts;   // fallback if null
    if (Array.isArray(shifts)) parts.push(shifts.join(' + '));
    const hpd = pattern.hoursPerDay ?? pattern.HoursPerDay; // fallback if null
    if (hpd) parts.push(`${hpd}h/day`);
    const dpw = pattern.daysPerWeek ?? pattern.DaysPerWeek; // fallback if null
    if (dpw) parts.push(`${dpw}d/wk`);
    return parts.length > 0 ? parts.join(' · ') : '—';
  }

  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[ResourceAllocationService] GET ${url} → ${err.status}`);
        return of(fallback); // return empty fallback so dashboard still renders
      })
    );
  }
}
