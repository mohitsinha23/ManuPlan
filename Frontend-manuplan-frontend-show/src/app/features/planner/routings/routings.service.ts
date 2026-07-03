import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

// Routing = the sequence of work center operations required to manufacture a product
export interface RoutingOperationDto {
  opSeq:        number;
  workCenterID: string;
  stdTime:      number;
  setupTime:    number;
}

export interface RoutingResponseDto {
  routingID:    string;
  productID:    string;
  productTitle: string;
  productSKU:   string;
  version:      string;
  operations:   RoutingOperationDto[];
  status:       string | number;  // Active=0, Inactive=1, Obsolete=2
  createdAt:    string;
}

export interface ProductDto {
  productID:   string;
  sku:         string;
  title:       string;
  productType: string | number;
}

export interface WorkCenterDto {
  workCenterID: string;
  name:         string;
  type:         string;
  status:       string;
}

// ── Frontend view models ──────────────────────────────────────

export interface RoutingOpRow {
  opSeq:          number;
  workCenterID:   string;
  workCenterName: string;    // resolved from workCenterMap
  workCenterType: string;
  stdTime:        number;
  stdTimeLabel:   string;    // "2.5 hrs" or "30 min"
  setupTime:      number;
  setupTimeLabel: string;
}

export interface RoutingRow {
  routingID:     string;
  routingIDShort: string;
  productID:     string;
  productTitle:  string;
  productSKU:    string;
  version:       string;
  status:        'Active' | 'Inactive' | 'Obsolete';
  statusNum:     0 | 1 | 2;
  opCount:       number;
  totalStdTime:  number;       // sum of all ops stdTime (in hours)
  totalTimeLabel: string;      // "5.5 hrs"
  operations:    RoutingOpRow[];
  createdAt:     string;
}

export interface RoutingPageData {
  rows:          RoutingRow[];
  totalCount:    number;
  activeCount:   number;
  inactiveCount: number;
  obsoleteCount: number;
  products:      ProductDto[];
  workCenters:   WorkCenterDto[];
}

// ── Payloads ──────────────────────────────────────────────────

export interface RoutingCreatePayload {
  productID:  string;
  version:    string;
  operations: { opSeq: number; workCenterID: string; stdTime: number; setupTime: number }[];
}

export interface RoutingStatusPayload {
  status: 0 | 1 | 2;
}

// ── Service ───────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class RoutingsService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                         // true while fetch is in flight
  readonly error   = signal<string | null>(null);          // non-null shows the error banner
  readonly data    = signal<RoutingPageData | null>(null); // assembled routing page view model

  // Loads routings, products, and work centers in parallel
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      routings:    this.safeGetWrapped<RoutingResponseDto[]>(`${this.api.routings}/all`, []),
      products:    this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
      workCenters: this.safeGet<WorkCenterDto[]>(`${this.api.capacity}/WorkCenter/GetAll`, []),
    }).subscribe({
      next: ({ routings, products, workCenters }) => {
        this.data.set(this.assemble(routings, products, workCenters));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load routings.');
        this.loading.set(false);
      },
    });
  }

  // ── CRUD ──────────────────────────────────────────────────
  create(payload: RoutingCreatePayload): Observable<any> {
    return this.http.post(`${this.api.routings}/create`, payload);
  }

  update(routingID: string, payload: RoutingCreatePayload): Observable<any> {
    return this.http.put(`${this.api.routings}/update/${routingID}`, payload);
  }

  // PATCH used for status-only transitions — avoids re-sending operations
  updateStatus(routingID: string, payload: RoutingStatusPayload): Observable<any> {
    return this.http.patch(`${this.api.routings}/status/${routingID}`, payload);
  }

  delete(routingID: string): Observable<any> {
    return this.http.delete(`${this.api.routings}/delete/${routingID}`);
  }

  // ── Assemble ──────────────────────────────────────────────

  // Enriches routing operations with work center names/types and computes total time
  private assemble(
    routings:    RoutingResponseDto[],
    products:    ProductDto[],
    workCenters: WorkCenterDto[]
  ): RoutingPageData {

    // workCenterMap: workCenterID → WorkCenterDto — for name/type lookups
    const wcMap = new Map(
      workCenters.map(wc => [wc.workCenterID.toLowerCase(), wc])
    );

    const rows: RoutingRow[] = routings.map(r => {
      const statusNum   = this.resolveStatusNum(r.status);
      const statusLabel = (['Active', 'Inactive', 'Obsolete'] as const)[statusNum];

      // Sort operations by sequence number before display
      const ops: RoutingOpRow[] = (r.operations ?? [])
        .sort((a, b) => a.opSeq - b.opSeq)
        .map(op => {
          const wc = wcMap.get((op.workCenterID ?? '').toLowerCase());
          return {
            opSeq:          op.opSeq,
            workCenterID:   op.workCenterID,
            workCenterName: wc?.name ?? `WC-${op.workCenterID.slice(-4).toUpperCase()}`, // safe navigation if null; fallback if null
            workCenterType: wc?.type ?? '—', // safe navigation if null; fallback if null
            stdTime:        op.stdTime,
            stdTimeLabel:   this.fmtTime(op.stdTime),
            setupTime:      op.setupTime,
            setupTimeLabel: op.setupTime > 0 ? this.fmtTime(op.setupTime) : '—',
          };
        });

      const totalStdTime = ops.reduce((s, o) => s + o.stdTime, 0);

      return {
        routingID:      r.routingID,
        routingIDShort: r.routingID.replace(/-/g, '').slice(-4).toUpperCase(),
        productID:      r.productID,
        productTitle:   r.productTitle || '—',
        productSKU:     r.productSKU  || '—',
        version:        r.version,
        status:         statusLabel,
        statusNum,
        opCount:        ops.length,
        totalStdTime,
        totalTimeLabel: this.fmtTime(totalStdTime),
        operations:     ops,
        createdAt:      this.timeAgo(r.createdAt),
      };
    });

    // Sort: Active → Inactive → Obsolete, then product name
    const order = { Active: 0, Inactive: 1, Obsolete: 2 };
    rows.sort((a, b) => {
      const diff = order[a.status] - order[b.status];
      return diff !== 0 ? diff : a.productTitle.localeCompare(b.productTitle);
    });

    return {
      rows,
      totalCount:    rows.length,
      activeCount:   rows.filter(r => r.status === 'Active').length,
      inactiveCount: rows.filter(r => r.status === 'Inactive').length,
      obsoleteCount: rows.filter(r => r.status === 'Obsolete').length,
      products,
      workCenters,
    };
  }

  // ── Helpers ───────────────────────────────────────────────
  private resolveStatusNum(s: string | number): 0 | 1 | 2 {
    const v = (s ?? '').toString().toLowerCase();
    if (v === 'inactive' || v === '1') return 1;
    if (v === 'obsolete' || v === '2') return 2;
    return 0;
  }

  // stdTime is stored in hours — display as "2h 30m" or "45 min"
  fmtTime(hours: number): string {
    if (!hours || hours <= 0) return '—';
    const h   = Math.floor(hours);
    const min = Math.round((hours - h) * 60);
    if (h === 0)   return `${min} min`;
    if (min === 0) return `${h}h`;
    return `${h}h ${min}m`;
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

  // Direct GET — expects the array as the response body (used for WorkCenter API)
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[RoutingsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }

  // Wrapped GET — unwraps { Data: [...] } envelope
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[RoutingsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
