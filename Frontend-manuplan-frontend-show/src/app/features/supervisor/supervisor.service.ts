import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, forkJoin, of, catchError, map } from 'rxjs';
import { environment } from '../../../environments/environment';

// ── Backend DTO shapes ──────────────────────────────────────────
// These mirror the raw JSON returned by the WorkExecution and Capacity APIs.

interface WorkOperationDto {
  opID:         string;
  woid:         string;
  opSeq:        number;
  workCenterID: string;
  startAt:      string | null;
  endAt:        string | null;
  status:       string;
}

interface WorkOrderDto {
  woid:         string;
  productID:    string;
  status:       string;
  qtyPlanned:   number;
  qtyCompleted: number;
  startDate:    string;
  dueDate:      string;
  operations:   WorkOperationDto[];
}

interface WorkCenterDto {
  workCenterID:  string;
  name:          string;
  type:          string;
  capacityUnits: number;
  status:        string;
}

// ── View models ─────────────────────────────────────────────────
// Assembled / enriched shapes that are safe to bind in templates.

export interface SupervisorKpis {
  activeWorkOrders:   number;
  opsInProgress:      number;
  overdueWorkOrders:  number;
  activeCenters:      number;
}

export interface SupervisorWorkOrderRow {
  woid:          string;
  shortId:       string;
  productID:     string;
  productName:   string;
  status:        string;
  statusVariant: 'success' | 'danger' | 'warning' | 'info';
  qtyPlanned:    number;
  qtyCompleted:  number;
  progressPct:   number;
  dueDate:       string;
  overdue:       boolean;
  totalOps:      number;
  doneOps:       number;
  inProgressOps: number;
}

export interface WorkCenterRow {
  workCenterID:  string;
  name:          string;
  type:          string;
  status:        string;
  totalOps:      number;
  pendingOps:    number;
  inProgressOps: number;
  onHoldOps:     number;
  completedOps:  number;
}

export interface SupervisorDashboardData {
  kpis:        SupervisorKpis;
  workOrders:  SupervisorWorkOrderRow[];
  workCenters: WorkCenterRow[];
}

@Injectable({ providedIn: 'root' })
export class SupervisorService {
  private readonly http = inject(HttpClient);  // makes HTTP requests
  private readonly api  = environment.api;     // base API URL config (work + capacity + products)

  // ── Public API ──────────────────────────────────────────────

  // Fetches work orders, work centers, and products in parallel, then assembles the view
  loadDashboard(): Observable<SupervisorDashboardData> {
    return forkJoin({
      workOrders:  this.safeGet<WorkOrderDto[]>(`${this.api.work}/WorkOrder/GetAll`, []),
      workCenters: this.safeGet<WorkCenterDto[]>(`${this.api.capacity}/WorkCenter/GetAll`, []),
      products:    this.safeGet<any>(`${this.api.products}/all`, []),
    }).pipe(
      map(({ workOrders, workCenters, products }) => {
        // Normalise product array — different API versions vary in casing
        const list = Array.isArray(products) ? products : (products?.data ?? []); // safe navigation if null / fallback if null
        const productMap = new Map<string, string>(
          list.map((p: any) => [
            (p.productID ?? p.ProductID ?? '').toLowerCase(),          // fallback if null
            p.title ?? p.Title ?? p.name ?? p.Name ?? p.sku ?? p.SKU ?? '', // fallback if null
          ])
        );
        return this.assemble(workOrders, workCenters, productMap);
      })
    );
  }

  // ── Assembly ────────────────────────────────────────────────

  // Transforms raw DTOs into view models; all display logic lives here, not in the component
  private assemble(
    rawOrders:   WorkOrderDto[],
    rawCenters:  WorkCenterDto[],
    productMap:  Map<string, string> = new Map(),
  ): SupervisorDashboardData {
    const orders  = Array.isArray(rawOrders)  ? rawOrders  : [];
    const centers = Array.isArray(rawCenters) ? rawCenters : [];

    // Flatten all operations across all work orders for KPI and WC calculations
    const allOps = orders.flatMap(wo =>
      Array.isArray(wo.operations) ? wo.operations : []
    );

    // ── KPIs ─────────────────────────────────────────────────
    const activeWorkOrders = orders.filter(wo => {
      const s = (wo.status ?? '').toLowerCase(); // safe navigation if null
      return s === 'released' || s === 'inprogress';
    }).length;

    const opsInProgress = allOps.filter(op =>
      (op.status ?? '').toLowerCase() === 'inprogress' // safe navigation if null
    ).length;

    const overdueWorkOrders = orders.filter(wo => {
      const s = (wo.status ?? '').toLowerCase(); // safe navigation if null
      if (s === 'completed' || s === 'cancelled') return false;
      const due = new Date(wo.dueDate).getTime();
      return !isNaN(due) && due < Date.now();
    }).length;

    // Work centers that have at least one active (pending/inprogress) op
    const activeCenterIds = new Set(
      allOps
        .filter(op => {
          const s = (op.status ?? '').toLowerCase(); // safe navigation if null
          return s === 'pending' || s === 'inprogress' || s === 'onhold';
        })
        .map(op => (op.workCenterID ?? '').toLowerCase()) // safe navigation if null
    );
    const activeCenters = activeCenterIds.size;

    const kpis: SupervisorKpis = {
      activeWorkOrders,
      opsInProgress,
      overdueWorkOrders,
      activeCenters,
    };

    // ── Work Order rows ───────────────────────────────────────
    const workOrders: SupervisorWorkOrderRow[] = orders
      .filter(wo => (wo.status ?? '').toLowerCase() !== 'cancelled') // safe navigation if null
      .map(wo => {
        const ops       = Array.isArray(wo.operations) ? wo.operations : [];
        const doneOps   = ops.filter(op => (op.status ?? '').toLowerCase() === 'completed').length; // safe navigation if null
        const ipOps     = ops.filter(op => (op.status ?? '').toLowerCase() === 'inprogress').length; // safe navigation if null
        // Guard against zero qtyPlanned to avoid division-by-zero
        const qty       = wo.qtyPlanned > 0 ? wo.qtyPlanned : 1;
        const progress  = Math.min(100, Math.round((wo.qtyCompleted / qty) * 100));
        const due       = new Date(wo.dueDate);
        const s         = (wo.status ?? '').toLowerCase();           // safe navigation if null
        const overdue   = !isNaN(due.getTime()) && due.getTime() < Date.now()
                          && s !== 'completed';

        return {
          woid:          wo.woid,
          shortId:       this.shortId(wo.woid),
          productID:     wo.productID,
          productName:   productMap.get((wo.productID ?? '').toLowerCase()) ?? wo.productID ?? '—', // fallback if null
          status:        this.statusLabel(wo.status),
          statusVariant: this.statusVariant(wo.status),
          qtyPlanned:    wo.qtyPlanned,
          qtyCompleted:  wo.qtyCompleted,
          progressPct:   progress,
          dueDate:       this.formatDate(wo.dueDate),
          overdue,
          totalOps:      ops.length,
          doneOps,
          inProgressOps: ipOps,
        };
      })
      .sort((a, b) => {
        // Overdue first, then by status priority
        if (a.overdue !== b.overdue) return a.overdue ? -1 : 1;
        const order = (s: string) =>
          s === 'In Progress' ? 0 : s === 'Released' ? 1 : s === 'Draft' ? 2 : 3;
        return order(a.status) - order(b.status);
      })
      .slice(0, 10); // cap at 10 rows for the dashboard widget

    // ── Work Center rows ──────────────────────────────────────

    // Build per-WC operation counts from all ops
    const wcOps = new Map<string, { total: number; pending: number; inProgress: number; onHold: number; done: number }>();

    allOps.forEach(op => {
      const key = (op.workCenterID ?? '').toLowerCase(); // safe navigation if null
      if (!key) return;
      const existing = wcOps.get(key) ?? { total: 0, pending: 0, inProgress: 0, onHold: 0, done: 0 };
      existing.total++;
      const s = (op.status ?? '').toLowerCase(); // safe navigation if null
      if (s === 'pending')    existing.pending++;
      if (s === 'inprogress') existing.inProgress++;
      if (s === 'onhold')     existing.onHold++;
      if (s === 'completed')  existing.done++;
      wcOps.set(key, existing);
    });

    // Sort work centers by busiest (most active ops) first
    const workCenters: WorkCenterRow[] = centers
      .map(wc => {
        const key    = wc.workCenterID.toLowerCase();
        const counts = wcOps.get(key) ?? { total: 0, pending: 0, inProgress: 0, onHold: 0, done: 0 };
        return {
          workCenterID:  wc.workCenterID,
          name:          wc.name,
          type:          wc.type,
          status:        wc.status,
          totalOps:      counts.total,
          pendingOps:    counts.pending,
          inProgressOps: counts.inProgress,
          onHoldOps:     counts.onHold,
          completedOps:  counts.done,
        };
      })
      .sort((a, b) => (b.inProgressOps + b.pendingOps) - (a.inProgressOps + a.pendingOps))
      .slice(0, 8); // cap at 8 rows for the dashboard widget

    return { kpis, workOrders, workCenters };
  }

  /** Release / advance a Work Order status (Draft→Released, etc.) */
  updateWorkOrderStatus(woid: string, newStatus: string): Observable<any> {
    return this.http.patch(
      `${this.api.work}/WorkOrder/UpdateStatus/${woid}`,
      { status: newStatus }
    );
  }

  // ── Helpers ─────────────────────────────────────────────────

  // Derives a short human-readable ID from the last 6 chars of the GUID
  private shortId(guid: string): string {
    if (!guid) return 'WO-—';
    return 'WO-' + guid.replace(/-/g, '').slice(-6).toUpperCase();
  }

  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  // Normalises inconsistent backend status strings to display labels
  private statusLabel(s: string): string {
    const map: Record<string, string> = {
      draft:      'Draft',
      released:   'Released',
      inprogress: 'In Progress',
      completed:  'Completed',
      cancelled:  'Cancelled',
    };
    return map[(s ?? '').toLowerCase()] ?? s ?? '—'; // safe navigation if null / fallback if null
  }

  private statusVariant(s: string): 'success' | 'danger' | 'warning' | 'info' {
    const v = (s ?? '').toLowerCase(); // safe navigation if null
    if (v === 'completed')  return 'success';
    if (v === 'cancelled')  return 'danger';
    if (v === 'inprogress') return 'warning';
    return 'info';
  }

  // Wraps HTTP GET with a fallback so one failing endpoint doesn't break the whole dashboard
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[SupervisorService] GET ${url} → ${err.status}`);
        return of(fallback); // return empty fallback so dashboard still renders
      })
    );
  }
}
