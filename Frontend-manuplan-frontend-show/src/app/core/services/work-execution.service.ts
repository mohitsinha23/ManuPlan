import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map, catchError, of, switchMap, forkJoin } from 'rxjs';
import { environment } from '../../../environments/environment';

// ── Raw DTOs from backend ────────────────────────────────────────

export interface WorkOperationDto {
  opID:         string;
  woid:         string;
  opSeq:        number;
  workCenterID: string;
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
  logID:         string;
  woid:          string;
  opID:          string;
  timestamp:     string;
  eventType:     string;
  details:       { qtyProduced?: number; scrapQty?: number; notes?: string; [key: string]: any } | null;
  performedByFK: string;
}

export interface CreateProductionLogDto {
  WOID:          string;
  OpID:          string;
  EventType:     typeof environment.workExecution.start | typeof environment.workExecution.stop | typeof environment.workExecution.output | typeof environment.workExecution.quality;
  DetailsJSON?:  string | null;
  PerformedByFK: string;
}

// ── Create Work Operation payload ────────────────────────────────
export interface CreateWorkOperationDto {
  WOID:           string;
  OpSeq:          number;
  WorkCenterID:   string;
  PlannedStartAt: string;
  PlannedEndAt:   string;
  AllocatedHours: number;
  AssignedToFK?:  string;
}

// ── Work Center lookup (for dropdowns) ───────────────────────────
export interface WorkCenterLookupDto {
  workCenterID:  string;
  name:          string;
  capacityUnits: number;
  status:        string;
}

// ── Create Work Order payload (CreatedBy is extracted from JWT on server — no need to send) ──
export interface CreateWorkOrderDto {
  productID:      string;
  bomVersion:     string;
  routingVersion: string;
  qtyPlanned:     number;
  startDate:      string;   // ISO date
  dueDate:        string;   // ISO date
}

// ── Product lookup DTO (subset of fields needed for WO display + creation) ──
export interface ProductLookupDto {
  productID:   string;
  sku:         string;
  title:       string;
  productType: string;   // "Finished" | "Component" | "Raw"
}

// ── View models ──────────────────────────────────────────────────

// Enriched work order row ready for table display — progressPct and overdue are pre-computed
export interface WorkOrderRow {
  woid:          string;
  shortId:       string;
  productID:     string;
  status:        string;
  statusVariant: typeof environment.iamService.success | typeof environment.iamService.danger | typeof environment.iamService.warning | typeof environment.iamService.info;
  qtyPlanned:    number;
  qtyCompleted:  number;
  progressPct:   number;
  startDate:     string;
  dueDate:       string;
  overdue:       boolean;
  totalOps:      number;
  completedOps:  number;
}

export interface OperationRow {
  opID:            string;
  shortOpId:       string;
  woid:            string;
  shortWoid:       string;
  opSeq:           number;
  workCenterID:    string;
  workCenterName:  string;
  status:          string;
  statusVariant:   typeof environment.iamService.success | typeof environment.iamService.danger | typeof environment.iamService.warning | typeof environment.iamService.info;
  startAt:         string;
  endAt:           string;
}

export interface ProductionLogRow {
  logID:        string;
  shortLogId:   string;
  woid:         string;
  shortWoid:    string;
  opID:         string;
  eventType:    string;
  qtyProduced:  number;
  scrapQty:     number;
  yieldPct:     number;
  notes:        string;
  loggedAt:     string;
  relativeTime: string;
}

@Injectable({ providedIn: 'root' })
export class WorkExecutionService {
  private readonly http = inject(HttpClient);              // provides HTTP methods for API calls
  private readonly api  = environment.api.work;            // base URL for work-execution endpoints
  private readonly constants = environment.workExecution;  // status strings, URL segments, labels
  private readonly iamConstants = environment.iamService;  // badge color constants shared with IAM

  // ── API calls ────────────────────────────────────────────────

  // Maps raw backend array to enriched view models; returns [] on HTTP error
  getWorkOrders(): Observable<WorkOrderRow[]> {
    return this.http.get<any[]>(`${this.api}${this.constants.getAll}`).pipe(
      map(raw => (Array.isArray(raw) ? raw : []).map(wo => this.mapWorkOrder(wo))),
      catchError(err => {
        console.warn(this.constants.warning, err.status);
        return of([]); // fallback if null
      })
    );
  }

  updateWorkOrderStatus(woid: string, status: string): Observable<any> {
    return this.http.patch(`${this.api}${this.constants.updateStatus}/${woid}`, { status });
  }

  updateOperationStatus(opId: string, dto: { status: string; outputQty?: number; scrapQty?: number; actualTime?: number }): Observable<any> {
    return this.http.patch(`${this.api}${this.constants.opStatus}/${opId}`, dto);
  }

  // Create a new Work Order. Server extracts CreatedBy from JWT.
  createWorkOrder(dto: CreateWorkOrderDto): Observable<any> {
    return this.http.post(`${this.api}${this.constants.create}`, dto);
  }

  /** Returns planID (string) if an Open WO-type planned order exists for this product, else null */
  hasOpenPlannedOrder(productID: string): Observable<boolean> {
    return this.getOpenPlannedOrderId(productID).pipe(map(id => id !== null));
  }

  /** Returns the planID of the first Open WO planned order for this product, or null */
  getOpenPlannedOrderId(productID: string): Observable<string | null> {
    return this.http.get<any[]>(`${environment.api.planning}${this.constants.plannedOrder}`).pipe(
      map(raw => {
        const orders = Array.isArray(raw) ? raw : [];
        const match = orders.find((o: any) => {
          const pid    = o.ProductID  ?? o.productID  ?? '';   // fallback if null
          const status = (o.Status    ?? o.status    ?? '').toLowerCase(); // fallback if null
          const type   = (o.SuggestedType ?? o.suggestedType ?? '').toLowerCase(); // fallback if null
          return pid.toLowerCase() === productID.toLowerCase()
              && type === this.constants.wo.toLowerCase()
              && (status === this.constants.open || status === this.constants.release);
        });
        return match ? (match.PlanID ?? match.planID ?? null) : null; // fallback if null
      }),
      catchError(() => of(null))
    );
  }

  // Fetch products for dropdown + name resolution in tables.
  // Filters out raw materials (cannot have WO).
  getProductsForWO(): Observable<ProductLookupDto[]> {
    return this.http.get<any>(`${environment.api.products}/all`).pipe(
      map((res: any) => {
        // Backend returns ApiResponse<List<ProductDto>> envelope
        const list = res?.data ?? res ?? []; // safe navigation if null
        return (Array.isArray(list) ? list : []).map((p: any) => ({
          productID:   p.productID,
          sku:         p.sku,
          title:       p.title,
          // productType may arrive as a numeric enum index — normalize to string label
          productType: typeof p.productType === this.constants.num
            ? [this.constants.finished, this.constants.component, this.constants.raw][p.productType] ?? this.constants.finished
            : (p.productType ?? this.constants.finished),
        }) as ProductLookupDto);
      }),
      catchError(err => {
        console.warn(this.constants.prod, err.status);
        return of([]);
      })
    );
  }

  createOperation(dto: CreateWorkOperationDto): Observable<any> {
    return this.http.post(`${this.api}${this.constants.operationCreate}`, dto);
  }

  // Normalizes inconsistent casing from the API (PascalCase vs camelCase)
  getWorkCentersForDropdown(): Observable<WorkCenterLookupDto[]> {
    return this.http.get<any[]>(`${environment.api.capacity}${this.constants.workCenter}`).pipe(
      map(raw => (Array.isArray(raw) ? raw : []).map(wc => ({
        workCenterID:  wc.workCenterID  ?? wc.WorkCenterID  ?? '',  // fallback if null
        name:          wc.name          ?? wc.Name          ?? '',  // fallback if null
        capacityUnits: wc.capacityUnits ?? wc.CapacityUnits ?? 0,  // fallback if null
        status:        wc.status        ?? wc.Status        ?? this.constants.active, // fallback if null
      } as WorkCenterLookupDto))),
      catchError(err => {
        console.warn(this.constants.workCenterGetAll, err.status);
        return of([]);
      })
    );
  }

  holdOperationsByWorkCenter(workCenterId: string): Observable<any> {
    return this.http.patch(`${this.api}${this.constants.HoldByWorkCenter}/${workCenterId}`, {});
  }

  createProductionLog(dto: CreateProductionLogDto): Observable<any> {
    return this.http.post(`${this.api}${this.constants.productionLogs}`, dto);
  }

  // forkJoin fetches work orders and work centers in parallel, then joins them for display
  getOperations(): Observable<OperationRow[]> {
    return forkJoin({
      orders:      this.http.get<any[]>(`${this.api}${this.constants.getAll}`).pipe(catchError(() => of([]))),
      workCenters: this.getWorkCentersForDropdown(),
    }).pipe(
      map(({ orders, workCenters }) => {
        // Build a lookup map so name resolution is O(1) per operation
        const wcMap = new Map<string, string>(
          workCenters.map(wc => [wc.workCenterID.toLowerCase(), wc.name])
        );
        const list = Array.isArray(orders) ? orders : [];
        return list.flatMap(wo => {
          const ops: any[] = wo.Operations ?? wo.operations ?? []; // fallback if null
          return Array.isArray(ops) ? ops.map((op: any) => this.mapOperation(op, wcMap)) : [];
        });
      }),
      catchError(err => {
        console.warn(this.constants.ops, err.status);
        return of([]);
      })
    );
  }

  // switchMap fetches logs for each WO sequentially; forkJoin within runs them in parallel
  getProductionLogs(): Observable<ProductionLogRow[]> {
    return this.http.get<any[]>(`${this.api}${this.constants.getAll}`).pipe(
      switchMap(orders => {
        const woids = (Array.isArray(orders) ? orders : [])
          .map((wo: any) => wo.WOID ?? wo.woid ?? wo.wOID ?? '') // fallback if null
          .filter(Boolean); // remove empty strings
        if (!woids.length) return of([]);
        return forkJoin(
          woids.map(woid =>
            this.http.get<any[]>(`${this.api}${this.constants.getByWorkOrder}/${woid}`).pipe(
              map(raw => (Array.isArray(raw) ? raw : []).map((l: any) => this.mapLog(l))),
              catchError(() => of([]))
            )
          )
        ).pipe(map(arrays => arrays.flat())); // merge per-WO arrays into a single flat list
      }),
      catchError(err => {
        console.warn(this.constants.log, err.status);
        return of([]);
      })
    );
  }

  // ── Mapping ──────────────────────────────────────────────────

  private mapWorkOrder(wo: any): WorkOrderRow {
    // Backend may return Pascal case (no CamelCase policy) or camelCase
    const woid       = wo.WOID       ?? wo.woid       ?? wo.wOID       ?? ''; // fallback if null
    const productID  = wo.ProductID  ?? wo.productID  ?? '';
    const status     = wo.Status     ?? wo.status     ?? '';
    const qtyPlanned = wo.QtyPlanned ?? wo.qtyPlanned ?? 0;
    const qtyDone    = wo.QtyCompleted ?? wo.qtyCompleted ?? 0;
    const startDate  = wo.StartDate  ?? wo.startDate  ?? '';
    const dueDate    = wo.DueDate    ?? wo.dueDate    ?? '';
    const ops: any[] = wo.Operations ?? wo.operations ?? [];

    const qty      = qtyPlanned > 0 ? qtyPlanned : 1; // avoid divide-by-zero
    const progress = Math.min(100, Math.round((qtyDone / qty) * 100)); // cap at 100%
    const due      = new Date(dueDate);
    const s        = (status ?? '').toLowerCase();
    // Overdue only if the due date has passed and the WO is still active
    const overdue  = !isNaN(due.getTime()) && due.getTime() < Date.now()
                     && s !== this.constants.completed && s !== this.constants.cancelled;
    return {
      woid,
      shortId:      this.shortId(woid, this.constants.wo.toUpperCase()),
      productID,
      status:       this.statusLabel(status),
      statusVariant:this.statusVariant(status),
      qtyPlanned,
      qtyCompleted: qtyDone,
      progressPct:  progress,
      startDate:    this.formatDate(startDate),
      dueDate:      this.formatDate(dueDate),
      overdue,
      totalOps:     Array.isArray(ops) ? ops.length : 0,
      completedOps: Array.isArray(ops) ? ops.filter((o: any) => (o.Status ?? o.status ?? '').toLowerCase() === this.constants.completed).length : 0,
    };
  }

  private mapOperation(op: any, wcMap?: Map<string, string>): OperationRow {
    // Backend may return Pascal case or camelCase
    const opID       = op.OpID         ?? op.opID        ?? op.oPID       ?? ''; // fallback if null
    const woid       = op.WOID         ?? op.woid        ?? op.wOID       ?? '';
    const opSeq      = op.OpSeq        ?? op.opSeq       ?? 0;
    const wcID       = op.WorkCenterID ?? op.workCenterID ?? '';
    const status     = op.Status       ?? op.status      ?? '';
    const startAt    = op.StartAt      ?? op.startAt     ?? null;
    const endAt      = op.EndAt        ?? op.endAt       ?? null;
    return {
      opID,
      shortOpId:      this.shortId(opID, this.constants.op.toUpperCase()),
      woid,
      shortWoid:      this.shortId(woid, this.constants.wo.toUpperCase()),
      opSeq,
      workCenterID:   wcID,
      // Falls back to raw ID if the work center wasn't in the dropdown list
      workCenterName: wcMap?.get(wcID.toLowerCase()) ?? wcID, // safe navigation if null
      status:         this.statusLabel(status),
      statusVariant:  this.statusVariant(status),
      startAt:        startAt ? this.formatDate(startAt) : '—',
      endAt:          endAt   ? this.formatDate(endAt)   : '—',
    };
  }

  private mapLog(l: any): ProductionLogRow {
    const logID     = l.LogID     ?? l.logID     ?? '';
    const woid      = l.WOID      ?? l.woid      ?? l.wOID     ?? '';
    const opID      = l.OpID      ?? l.opID      ?? l.oPID     ?? null;
    const timestamp = l.Timestamp ?? l.timestamp ?? '';
    const eventType = l.EventType ?? l.eventType ?? '';
    const rawDetails = l.Details  ?? l.details   ?? null;
    // Details may arrive as a JSON string or already-parsed object
    const details   = typeof rawDetails === this.constants.str
      ? (() => { try { return JSON.parse(rawDetails); } catch { return {}; } })()
      : (rawDetails ?? {});
    const qtyProduced = details.qtyProduced ?? details.QtyProduced ?? 0;
    const scrapQty    = details.scrapQty    ?? details.ScrapQty    ?? 0;
    const total       = qtyProduced + scrapQty;
    // yieldPct = good units / total units; defaults to 100% when no output recorded
    const yieldPct    = total > 0 ? Math.round((qtyProduced / total) * 100) : 100;
    return {
      logID,
      shortLogId:   this.shortId(logID, this.constants.ll.toUpperCase()),
      woid,
      shortWoid:    this.shortId(woid, this.constants.wo.toUpperCase()),
      opID:         opID ?? '—', // fallback if null
      eventType:    this.statusLabel(eventType) || eventType || '—',
      qtyProduced,
      scrapQty,
      yieldPct,
      notes:        details.notes ?? details.Notes ?? '—',
      loggedAt:     this.formatDate(timestamp),
      relativeTime: this.relativeTime(timestamp),
    };
  }

  // ── Shared helpers ───────────────────────────────────────────

  // Translates raw status strings from the API to localized display labels
  statusLabel(s: string): string {
    const map: Record<string, string> = {
      draft:      this.constants.draft,
      released:   this.constants.released,
      inprogress: this.constants.inProgressStatus,
      onhold:     this.constants.onHoldStatus,
      completed:  this.constants.completedStatus,
      cancelled:  this.constants.cancelledStatus,
      pending:    this.constants.pending,
    };
    return map[(s ?? '').toLowerCase()] ?? s ?? '—'; // fallback if null
  }

  // Returns a pill variant for badge coloring based on work order/operation status
  statusVariant(s: string): typeof this.iamConstants.success | typeof this.iamConstants.danger | typeof this.iamConstants.warning | typeof this.iamConstants.info {
    const v = (s ?? '').toLowerCase();
    if (v === this.constants.completed)  return this.iamConstants.success;
    if (v === this.constants.cancelled)  return this.iamConstants.danger;
    if (v === this.constants.inprogress) return this.iamConstants.warning;
    if (v === this.constants.onhold)     return this.iamConstants.danger;
    return this.iamConstants.info;
  }

  // Produces a short readable ID like "WO-A3F9C2" from the last 6 chars of the GUID
  private shortId(guid: string, prefix: string): string {
    if (!guid) return `${prefix}-—`;
    return `${prefix}-${guid.replace(/-/g, '').slice(-6).toUpperCase()}`;
  }

  // Formats an ISO date string to a locale-friendly short date (e.g. "Jun 9, 2026")
  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString(this.constants.enus, { month: 'short', day: 'numeric', year: 'numeric' });
  }

  // Converts an ISO timestamp to a human-readable relative string (e.g. "3h ago")
  private relativeTime(iso: string): string {
    try {
      const diff = Date.now() - new Date(iso).getTime();
      const mins = Math.floor(diff / 60000);
      if (mins < 1)  return this.iamConstants.justnow;
      if (mins < 60) return `${mins}m ago`;
      const hrs = Math.floor(mins / 60);
      if (hrs < 24)  return `${hrs}h ago`;
      return `${Math.floor(hrs / 24)}d ago`;
    } catch { return '—'; }
  }
}
