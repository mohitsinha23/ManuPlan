import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, catchError, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DEFAULT_GUID } from '../../shared/constants/common.constants';

// ── Raw DTOs ───────────────────────────────────────────────────────

export interface MaintenancePlanDto {
  maintID:        number;
  workCenterID:   string;
  frequencyHours: number | null;
  frequencyDays:  number | null;
  taskListJSON:   string;
  nextDueAt:      string;
  status:         string | number;  // "Active" | "Suspended" | "Decommissioned" or enum int
  activeWOCount:  number;
}

export interface MaintenanceWODto {
  mWOID:           number;
  maintID:         number | null;
  workCenterID:    string;
  reportedAt:      string;
  startedAt:       string | null;
  completedAt:     string | null;
  downtimeMinutes: number;
  performedByFK:   string;
  status:          string | number;  // "Reported" | "InProgress" | "Completed" | "Verified"
  notes:           string | null;
  isBreakdown:     boolean;
  durationMinutes: number | null;
}

export interface WorkCenterLite {
  workCenterID: string;
  name:         string;
}

// ── View models ───────────────────────────────────────────────────

export interface PlanRow {
  planID:         string;
  shortId:        string;
  workCenterID:   string;
  workCenterName: string;
  frequencyDays:  number;
  frequencyHours: number;
  taskList:       string;
  nextDueAt:      string;
  rawNextDueAt:   string;
  isOverdue:      boolean;
  daysUntilDue:   number | null;
  status:         string;
  statusVariant:  'success' | 'warning' | 'danger';
  activeWOCount:  number;
}

export interface MwoRow {
  mwoID:           string;
  shortId:         string;
  maintID:         string;
  workCenterID:    string;
  workCenterName:  string;
  // isBreakdown = true means unplanned breakdown; false means scheduled maintenance
  isBreakdown:     boolean;
  typeLabel:       string;
  typeVariant:     'danger' | 'info';
  status:          string;
  statusVariant:   'success' | 'danger' | 'warning' | 'info';
  reportedAt:      string;   // formatted display
  rawReportedAt:   string;   // ISO string for PUT payload
  startedAt:       string;
  completedAt:     string;
  downtimeMinutes: number;
  notes:           string;
}

// MTBF = Mean Time Between Failures; MTTR = Mean Time To Repair — standard maintenance KPIs
export interface MaintenanceKpis {
  totalPlans:      number;
  overduePlans:    number;
  openMWOs:        number;
  inProgressMWOs:  number;
  completedMWOs:   number;
  avgDowntimeMin:  number;
  mtbfDays:        number;
  mttrHours:       number;
}

export interface CreatePlanDto {
  workCenterID:  string;
  frequencyDays: number;
  taskListJSON:  string;
  nextDueAt:     string;
  status:        string;
}

export interface CreateMwoDto {
  workCenterID:    string;
  maintID?:        number;
  reportedAt:      string;
  downtimeMinutes: number;
  performedByFK:   string;
  status:          string;
  notes?:          string;
  // NOTE: isBreakdown is NOT in CreateMaintenanceWODto — backend sets it separately
}

export interface UpdateMwoStatusDto {
  workCenterID:    string;
  reportedAt:      string;
  startedAt?:      string;
  downtimeMinutes: number;
  performedByFK:   string;
  status:          string;
  notes?:          string;
}

// ── Service ───────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class MaintenanceService {
  private readonly http = inject(HttpClient);               // makes HTTP requests
  private readonly api  = environment.api.maintenance;      // base URL for Maintenance microservice

  // ── Work Centers ──────────────────────────────────────────────

  getWorkCenters(): Observable<WorkCenterLite[]> {
    return this.http.get<any>(`${environment.api.capacity}/WorkCenter/GetAll`).pipe(
      map(res => {
        const list = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null / fallback if null
        return list.map((wc: any) => ({
          workCenterID: wc.workCenterID ?? wc.WorkCenterID ?? '',             // fallback if null
          name:         wc.name ?? wc.Name ?? wc.workCenterName ?? wc.WorkCenterName ?? wc.workCenterID ?? '', // fallback if null
        }) as WorkCenterLite);
      }),
      catchError(() => of([]))
    );
  }

  // ── Maintenance Plans ─────────────────────────────────────────

  getPlans(): Observable<PlanRow[]> {
    return this.http.get<any>(`${this.api}/plans`).pipe(
      map(res => {
        const raw: MaintenancePlanDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null / fallback if null
        return raw.map(p => this.mapPlan(p));
      }),
      catchError(err => {
        console.warn('[MaintenanceService] GET plans →', err.status);
        return of([]);
      })
    );
  }

  createPlan(dto: CreatePlanDto): Observable<any> {
    return this.http.post(`${this.api}/plans`, dto);
  }

  deletePlan(id: number): Observable<any> {
    return this.http.delete(`${this.api}/plans/${id}`);
  }

  // ── Maintenance Work Orders ───────────────────────────────────
  // MWO = Maintenance Work Order — tracks a single maintenance or breakdown event

  getMWOs(): Observable<MwoRow[]> {
    return this.http.get<any>(`${this.api}/work-orders`).pipe(
      map(res => {
        const raw: MaintenanceWODto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null / fallback if null
        return raw.map(w => this.mapMwo(w));
      }),
      catchError(err => {
        console.warn('[MaintenanceService] GET work-orders →', err.status);
        return of([]);
      })
    );
  }

  createMWO(dto: CreateMwoDto): Observable<any> {
    return this.http.post(`${this.api}/work-orders`, dto);
  }

  // Transitions MWO to InProgress; sends a full PUT (backend requires all fields)
  startMWO(id: number, row: MwoRow): Observable<any> {
    const dto: UpdateMwoStatusDto = {
      workCenterID:    row.workCenterID,
      reportedAt:      row.rawReportedAt || new Date().toISOString(),
      startedAt:       new Date().toISOString(),
      downtimeMinutes: row.downtimeMinutes,
      performedByFK:   DEFAULT_GUID,
      status:          'InProgress',
      notes:           row.notes !== '—' ? row.notes : undefined,
    };
    return this.http.put(`${this.api}/work-orders/${id}`, dto);
  }

  completeMWO(id: number): Observable<any> {
    return this.http.post(`${this.api}/work-orders/${id}/complete`, {});
  }

  // ── Dashboard aggregation ─────────────────────────────────────

  // MTBF is approximated from active plan frequencies; MTTR from completed MWO downtimes
  buildKpis(plans: PlanRow[], mwos: MwoRow[]): MaintenanceKpis {
    const overdue    = plans.filter(p => p.isOverdue && p.status.toLowerCase() === 'active').length;
    const openMWOs   = mwos.filter(w => w.status.toLowerCase() === 'reported').length;
    const inProgress = mwos.filter(w => w.status.toLowerCase() === 'inprogress').length;
    const completed  = mwos.filter(w => w.status.toLowerCase() === 'completed' || w.status.toLowerCase() === 'verified');
    const downtimes  = mwos.filter(w => w.downtimeMinutes > 0).map(w => w.downtimeMinutes);
    const avgDowntime = downtimes.length > 0
      ? Math.round(downtimes.reduce((a, b) => a + b, 0) / downtimes.length)
      : 0;

    const completedDowntimes = completed.filter(w => w.downtimeMinutes > 0).map(w => w.downtimeMinutes);
    const mttrMins = completedDowntimes.length > 0
      ? completedDowntimes.reduce((a, b) => a + b, 0) / completedDowntimes.length
      : 0;

    const freqs = plans.filter(p => p.status.toLowerCase() === 'active').map(p => p.frequencyDays).filter(d => d > 0);
    const mtbf  = freqs.length > 0
      ? Math.round(freqs.reduce((a, b) => a + b, 0) / freqs.length)
      : 0;

    return {
      totalPlans:     plans.length,
      overduePlans:   overdue,
      openMWOs,
      inProgressMWOs: inProgress,
      completedMWOs:  completed.length,
      avgDowntimeMin: avgDowntime,
      mtbfDays:       mtbf,
      mttrHours:      Math.round((mttrMins / 60) * 10) / 10, // convert minutes to hours, 1 decimal
    };
  }

  // ── Mapping ──────────────────────────────────────────────────

  private mapPlan(p: MaintenancePlanDto): PlanRow {
    // Backend may serialize MaintID as maintID / mAintID — find it dynamically
    const rawP: any = p;
    const planKey = Object.keys(rawP).find(k => k.toLowerCase() === 'maintid');
    const planNum = planKey ? rawP[planKey] : 0;
    if (!planNum) console.warn('[MaintenanceService] mapPlan: could not find MaintID in', Object.keys(rawP));

    const now          = Date.now();
    const nextDueMs    = p.nextDueAt ? new Date(p.nextDueAt).getTime() : null;
    const rawStatus    = typeof p.status === 'number'
      ? (['Active', 'Suspended', 'Decommissioned'][p.status] ?? 'Active') // fallback if null
      : (p.status ?? 'Active');                                            // fallback if null
    const st           = rawStatus.toLowerCase();
    const isActive     = st === 'active';
    const isOverdue    = nextDueMs != null && nextDueMs < now && isActive;
    const daysUntilDue = nextDueMs != null
      ? Math.ceil((nextDueMs - now) / (1000 * 60 * 60 * 24)) // convert ms to days
      : null;

    let statusVariant: 'success' | 'warning' | 'danger' = 'success';
    if (!isActive)                                                  statusVariant = 'danger';
    else if (isOverdue)                                             statusVariant = 'danger';
    else if (daysUntilDue !== null && daysUntilDue <= 7)           statusVariant = 'warning';

    // taskListJSON stores a JSON array of task strings; parse and join for display
    let taskList = '—';
    if (p.taskListJSON) {
      try {
        const tasks = JSON.parse(p.taskListJSON);
        taskList = Array.isArray(tasks) ? tasks.join(', ') : String(tasks);
      } catch { taskList = p.taskListJSON; }
    }

    return {
      planID:         String(planNum),
      shortId:        `MP-${String(planNum).padStart(4, '0')}`,
      workCenterID:   p.workCenterID,
      workCenterName: p.workCenterID,   // resolved by component after fetching work centers
      frequencyDays:  p.frequencyDays ?? 0,  // fallback if null
      frequencyHours: p.frequencyHours ?? 0, // fallback if null
      taskList,
      nextDueAt:      this.formatDate(p.nextDueAt),
      rawNextDueAt:   p.nextDueAt,
      isOverdue,
      daysUntilDue,
      status:         rawStatus,
      statusVariant,
      activeWOCount:  p.activeWOCount,
    };
  }

  private mapMwo(w: MaintenanceWODto): MwoRow {
    const rawStatus = typeof w.status === 'number'
      ? (['Reported', 'InProgress', 'Completed', 'Verified'][w.status] ?? 'Reported') // fallback if null
      : (w.status ?? 'Reported');                                                      // fallback if null
    const st = rawStatus.toLowerCase();

    // Backend may serialize MWOID as mWOID / mwoID / mwoId / mWoId — find it dynamically
    const rawId: any = w;
    const mwoKey = Object.keys(rawId).find(k => k.toLowerCase() === 'mwoid');
    const numId  = mwoKey ? rawId[mwoKey] : 0;
    if (!numId) console.warn('[MaintenanceService] mapMwo: could not find MWOID in', Object.keys(rawId));

    return {
      mwoID:           String(numId),
      shortId:         `MWO-${String(numId).padStart(4, '0')}`,
      maintID:         (() => { const k = Object.keys(rawId).find(x => x.toLowerCase() === 'maintid'); return k ? String(rawId[k]) : '—'; })(),
      workCenterID:    w.workCenterID,
      workCenterName:  w.workCenterID,  // resolved by component
      isBreakdown:     w.isBreakdown,
      typeLabel:       w.isBreakdown ? 'Breakdown' : 'Maintenance',
      typeVariant:     w.isBreakdown ? 'danger' : 'info',
      status:          rawStatus,
      statusVariant:   st === 'completed' || st === 'verified' ? 'success'
                     : st === 'inprogress'                     ? 'warning'
                     : st === 'reported'                       ? 'info'
                     : 'danger',
      reportedAt:      this.formatDate(w.reportedAt),
      rawReportedAt:   w.reportedAt ?? new Date().toISOString(), // fallback if null
      startedAt:       this.formatDate(w.startedAt),
      completedAt:     this.formatDate(w.completedAt),
      downtimeMinutes: w.downtimeMinutes,
      notes:           w.notes ?? '—',  // fallback if null
    };
  }

  // ── Helpers ──────────────────────────────────────────────────

  private formatDate(iso: string | null | undefined): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }
}
