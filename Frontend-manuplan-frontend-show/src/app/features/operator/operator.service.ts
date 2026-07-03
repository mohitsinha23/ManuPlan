import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, forkJoin, of, catchError, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/auth/auth.service';

// ── Backend DTO shapes ──────────────────────────────────────────
// These mirror the raw JSON returned by the WorkExecution API.

export interface WorkOperationDto {
  opID:         string;
  woid:         string;
  opSeq:        number;
  workCenterID: string;
  assignedToFK: string | null;
  startAt:      string | null;
  endAt:        string | null;
  status:       string;
}

export interface WorkOrderDto {
  woid:         string;
  productID:    string;
  status:       string;
  qtyPlanned:   number;
  qtyCompleted: number;
  startDate:    string;
  dueDate:      string;
  operations:   WorkOperationDto[];
}

export interface ProductionLogDto {
  logID:        string;
  woid:         string;
  opID:         string | null;
  loggedAt:     string;
  qtyProduced:  number;
  scrapQty:     number;
  notes:        string | null;
}

// ── View models for the component ──────────────────────────────
// These are assembled / enriched versions of the DTOs, safe to bind in templates.

export interface OperatorKpis {
  activeWorkOrders:  number;
  operationsPending: number;
  completedToday:    number;
  logsToday:         number;
}

export interface WorkOrderRow {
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
  opCount:       number;
  pendingOps:    number;
}

export interface OperationRow {
  opID:           string;
  woid:           string;
  shortWoid:      string;
  opSeq:          number;
  workCenterID:   string;
  workCenterName: string;
  status:         string;
  statusVariant: 'success' | 'danger' | 'warning' | 'info';
  startAt:      string;
  endAt:        string;
}

export interface OperatorDashboardData {
  kpis:       OperatorKpis;
  workOrders: WorkOrderRow[];
  operations: OperationRow[];
}

@Injectable({ providedIn: 'root' })
export class OperatorService {
  private readonly http = inject(HttpClient);    // makes HTTP requests
  private readonly auth = inject(AuthService);   // current user ID for filtering operator-scoped data
  private readonly api  = environment.api.work;  // base URL for WorkExecution microservice

  // ── Public API ──────────────────────────────────────────────

  // Fetches all data sources in parallel, then assembles the dashboard view model
  loadDashboard(): Observable<OperatorDashboardData> {
    const operatorId = this.getCurrentOperatorId();

    return forkJoin({
      workOrders: this.safeGet<WorkOrderDto[]>(
        `${this.api}/WorkOrder/GetByAssignedOperator/${operatorId}`,
        []
      ),
      logs:        this.safeGet<ProductionLogDto[]>(`${this.api}/ProductionLog/GetAll`, []),
      products:    this.safeGet<any>(`${environment.api.products}/all`, []),
      workCenters: this.safeGet<any[]>(`${environment.api.capacity}/WorkCenter/GetAll`, []),
    }).pipe(
      map(({ workOrders, logs, products, workCenters }) => {
        // Normalise product and work-center arrays — different API versions vary in casing
        const list = Array.isArray(products) ? products : (products?.data ?? []); // safe navigation if null / fallback if null
        const productMap = new Map<string, string>(
          list.map((p: any) => [
            (p.productID ?? p.ProductID ?? '').toLowerCase(),          // fallback if null
            p.title ?? p.Title ?? p.name ?? p.Name ?? p.sku ?? p.SKU ?? '', // fallback if null
          ])
        );
        const wcList = Array.isArray(workCenters) ? workCenters : [];
        const wcMap = new Map<string, string>(
          wcList.map((wc: any) => [
            (wc.workCenterID ?? wc.WorkCenterID ?? '').toLowerCase(), // fallback if null
            wc.name ?? wc.Name ?? '',                                 // fallback if null
          ])
        );
        return this.assemble(workOrders, logs, productMap, wcMap);
      })
    );
  }

  // ── Helpers ─────────────────────────────────────────────────

  private getCurrentOperatorId(): string {
    const user = this.auth.user();
    if (!user?.userId) {                // safe navigation if null
      console.warn('[OperatorService] No user logged in or userId not available');
      return '';
    }
    return user.userId;
  }

  // ── Assembly ────────────────────────────────────────────────

  // Transforms raw DTOs into the view models consumed by the dashboard component
  private assemble(
    rawOrders:  WorkOrderDto[],
    rawLogs:    ProductionLogDto[],
    productMap: Map<string, string> = new Map(),
    wcMap:      Map<string, string> = new Map(),
  ): OperatorDashboardData {
    const orders = Array.isArray(rawOrders) ? rawOrders : [];
    const logs   = Array.isArray(rawLogs)   ? rawLogs   : [];
    const currentOperatorId = this.getCurrentOperatorId();

    const todayStart = new Date();
    todayStart.setHours(0, 0, 0, 0); // midnight boundary for "today" KPIs
    const todayMs = todayStart.getTime();

    // ── KPIs ─────────────────────────────────────────────────
    const activeWorkOrders = orders.filter(wo => {
      const s = (wo.status ?? '').toLowerCase(); // safe navigation if null
      return s === 'released' || s === 'inprogress';
    }).length;

    // Only count operations assigned to the current operator
    const allOps = orders.flatMap(wo =>
      Array.isArray(wo.operations) ? wo.operations : []
    ).filter(op => op.assignedToFK === currentOperatorId);

    const operationsPending = allOps.filter(op => {
      const s = (op.status ?? '').toLowerCase(); // safe navigation if null
      return s === 'pending' || s === 'inprogress';
    }).length;

    const completedToday = orders.filter(wo => {
      const s = (wo.status ?? '').toLowerCase(); // safe navigation if null
      if (s !== 'completed') return false;
      // dueDate used as proxy — ideally would be completedAt
      const t = new Date(wo.dueDate).getTime();
      return !isNaN(t) && t >= todayMs;
    }).length;

    const logsToday = logs.filter(l => {
      // Handle inconsistent timestamp field casing across API versions
      const raw = (l as any).Timestamp ?? (l as any).timestamp ?? l.loggedAt; // fallback if null
      const t = new Date(raw).getTime();
      return !isNaN(t) && t >= todayMs;
    }).length;

    const kpis: OperatorKpis = {
      activeWorkOrders,
      operationsPending,
      completedToday,
      logsToday,
    };

    // ── Work Order rows (active first, then by due date) ─────
    const workOrders: WorkOrderRow[] = orders
      .filter(wo => {
        const s = (wo.status ?? '').toLowerCase(); // safe navigation if null
        return s !== 'cancelled';
      })
      .map(wo => {
        const ops      = Array.isArray(wo.operations) ? wo.operations : [];
        const assignedOps = ops.filter(op => op.assignedToFK === currentOperatorId);
        const pending  = assignedOps.filter(op => {
          const s = (op.status ?? '').toLowerCase(); // safe navigation if null
          return s === 'pending' || s === 'inprogress';
        }).length;
        // Guard against zero qtyPlanned to avoid division-by-zero
        const qty      = wo.qtyPlanned > 0 ? wo.qtyPlanned : 1;
        const progress = Math.min(100, Math.round((wo.qtyCompleted / qty) * 100));
        const due      = new Date(wo.dueDate);
        const overdue  = !isNaN(due.getTime()) && due.getTime() < Date.now()
                         && (wo.status ?? '').toLowerCase() !== 'completed'; // safe navigation if null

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
          opCount:       assignedOps.length,
          pendingOps:    pending,
        };
      })
      .sort((a, b) => {
        // Active first, then completed, then by overdue
        const order = (s: string) =>
          s === 'In Progress' ? 0 :
          s === 'Released'    ? 1 :
          s === 'Draft'       ? 2 : 3;
        const diff = order(a.status) - order(b.status);
        if (diff !== 0) return diff;
        return a.overdue === b.overdue ? 0 : a.overdue ? -1 : 1;
      })
      .slice(0, 8); // cap at 8 rows for the dashboard widget

    // ── Operation rows (pending/in-progress only) ────────────
    const operations: OperationRow[] = allOps
      .filter(op => {
        const s = (op.status ?? '').toLowerCase(); // safe navigation if null
        return s === 'pending' || s === 'inprogress';
      })
      .map(op => ({
        opID:           op.opID,
        woid:           op.woid,
        shortWoid:      this.shortId(op.woid),
        opSeq:          op.opSeq,
        workCenterID:   op.workCenterID,
        workCenterName: wcMap.get((op.workCenterID ?? '').toLowerCase()) ?? op.workCenterID ?? '—', // fallback if null
        status:         this.statusLabel(op.status),
        statusVariant: this.statusVariant(op.status),
        startAt:       op.startAt ? this.formatDate(op.startAt) : '—',
        endAt:         op.endAt   ? this.formatDate(op.endAt)   : '—',
      }))
      .sort((a, b) => {
        // In-progress first, then by opSeq
        if (a.status !== b.status) {
          return a.status === 'In Progress' ? -1 : 1;
        }
        return a.opSeq - b.opSeq;
      })
      .slice(0, 8); // cap at 8 rows for the dashboard widget

    return { kpis, workOrders, operations };
  }

  /** Advance a Work Order status (Released→InProgress, InProgress→Completed) */
  updateWorkOrderStatus(woid: string, newStatus: string): Observable<any> {
    return this.http.patch(
      `${this.api}/WorkOrder/UpdateStatus/${woid}`,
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
      pending:    'Pending',
    };
    return map[(s ?? '').toLowerCase()] ?? s ?? '—'; // safe navigation if null / fallback if null
  }

  private statusVariant(s: string): 'success' | 'danger' | 'warning' | 'info' {
    const v = (s ?? '').toLowerCase(); // safe navigation if null
    if (v === 'completed')  return 'success';
    if (v === 'cancelled')  return 'danger';
    if (v === 'inprogress') return 'warning';
    if (v === 'released')   return 'info';
    return 'info';
  }

  // Wraps HTTP GET with a fallback so one failing endpoint doesn't break the whole dashboard
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[OperatorService] GET ${url} → ${err.status}`);
        return of(fallback); // return empty fallback so dashboard still renders
      })
    );
  }
}
