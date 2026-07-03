import { Injectable, inject, signal } from '@angular/core';
import { HttpClient }                 from '@angular/common/http';
import { forkJoin, of, catchError, map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

// MRP Run = one execution of Material Requirements Planning
interface MrpRunDto {
  runID:              string;
  runDate:            string;
  generatedAt:        string;
  status:             string | number;
  parametersJSON:     any;   // object from .NET serializer
  resultsSummaryJSON: any;   // object from .NET serializer
  generatedBy:        string;
}

interface ProductDto {
  productID: string;
  sku:       string;
  title:     string;
}

interface PlannedOrderDto {
  planID:        string;
  productID:     string;
  qty:           number;
  requiredDate:  string;
  suggestedType: string;
  status:        string;
  runID:         string;
}

// ── Frontend view models ──────────────────────────────────────

// Per-component breakdown from resultsSummaryJSON
export interface ComponentResult {
  componentName:  string;
  requiredQty:    number;
  availableStock: number;
  netRequirement: number;
  orderCreated:   boolean;
}

export interface MrpRunRow {
  runID:        string;
  runIDShort:   string;
  product:      string;
  productID:    string;
  qtyPlanned:   number;
  requiredDate: string;
  woCount:      number;
  poCount:      number;
  status:       'Completed' | 'Failed' | 'Pending' | 'Running';
  runDate:      string;       // timeAgo
  rawRunDate:   string;       // ISO for sorting
  componentResults: ComponentResult[];
  errorMessage: string;
}

export interface MrpRunsPageData {
  rows:           MrpRunRow[];
  totalCount:     number;
  completedCount: number;
  failedCount:    number;
  lastRun:        MrpRunRow | null;
}

// ── Service ───────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class MrpRunsService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                       // true while fetch is in flight
  readonly error   = signal<string | null>(null);        // non-null shows the error banner
  readonly data    = signal<MrpRunsPageData | null>(null); // assembled runs page view model

  // Loads runs, products, and orders in parallel to enrich run rows with WO/PO counts
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      runs:     this.safeGet<MrpRunDto[]>(`${this.api.planning}/MRP/GetAll`, []),
      products: this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
      orders:   this.safeGet<PlannedOrderDto[]>(`${this.api.planning}/PlannedOrder/GetAll`, []),
    }).subscribe({
      next: ({ runs, products, orders }) => {
        this.data.set(this.assemble(runs, products, orders));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load MRP runs.');
        this.loading.set(false);
      },
    });
  }

  // ── Assemble ──────────────────────────────────────────────────
  private assemble(
    runs:     MrpRunDto[],
    products: ProductDto[],
    orders:   PlannedOrderDto[]
  ): MrpRunsPageData {

    const productMap = new Map(
      products.map(p => [p.productID.toLowerCase(), p.title || p.sku])
    );

    // Group planned orders by runID for WO/PO counts
    const woByRun = new Map<string, number>();
    const poByRun = new Map<string, number>();
    orders.forEach(o => {
      const rid = (o.runID ?? '').toLowerCase();
      if (!rid) return;
      const type = (o.suggestedType ?? '').toUpperCase();
      if (type === 'WO') woByRun.set(rid, (woByRun.get(rid) ?? 0) + 1);
      if (type === 'PO') poByRun.set(rid, (poByRun.get(rid) ?? 0) + 1);
    });

    const rows: MrpRunRow[] = runs.map(r => {
      const rid    = r.runID.toLowerCase();
      const status = this.resolveStatus(r.status);

      // parametersJSON and resultsSummaryJSON come back as objects (not strings)
      // from .NET's JSON serializer — access them directly, no JSON.parse needed
      let productID    = '';
      let qtyPlanned   = 0;
      let requiredDate = '—';

      // Safely handle both pre-parsed objects and raw JSON strings
      const params = (typeof r.parametersJSON === 'string')
        ? (() => { try { return JSON.parse(r.parametersJSON); } catch { return {}; } })()
        : (r.parametersJSON ?? {}) as any;

      productID    = params.productID        ?? params.ProductID        ?? ''; // fallback if null
      qtyPlanned   = Number(params.finalProductQty ?? params.FinalProductQty ?? 0); // fallback if null
      const rd     = params.requiredDate     ?? params.RequiredDate     ?? ''; // fallback if null
      requiredDate = rd ? this.fmtDate(rd) : '—';

      // resultsSummaryJSON — same treatment as parametersJSON
      const summary = (typeof r.resultsSummaryJSON === 'string')
        ? (() => { try { return JSON.parse(r.resultsSummaryJSON); } catch { return {}; } })()
        : (r.resultsSummaryJSON ?? {}) as any;

      const componentResults: ComponentResult[] = [];
      let errorMessage = '';

      const raw = summary?.ComponentResults ?? summary?.componentResults ?? []; // safe navigation if null; fallback if null
      raw.forEach((c: any) => {
        componentResults.push({
          componentName:  c.ComponentName  ?? c.componentName  ?? 'Unknown',
          requiredQty:    Number(c.RequiredQty    ?? c.requiredQty    ?? 0),
          availableStock: Number(c.AvailableStock ?? c.availableStock ?? 0),
          netRequirement: Number(c.NetRequirement ?? c.netRequirement ?? 0),
          orderCreated:   Boolean(c.OrderCreated  ?? c.orderCreated  ?? false),
        });
      });
      errorMessage = summary?.Message ?? summary?.message ?? '';

      // Also read FinalProductQty from resultsSummaryJSON if not in params
      // (first run in data has no finalProductQty in parametersJSON)
      if (qtyPlanned === 0) {
        qtyPlanned = Number(summary?.FinalProductQty ?? summary?.finalProductQty ?? 0);
      }

      const product = productMap.get(productID.toLowerCase())
        ?? (productID ? `Product ${productID.slice(-4).toUpperCase()}` : '—');

      return {
        runID:            r.runID,
        runIDShort:       r.runID.replace(/-/g, '').slice(-4).toUpperCase(),
        product,
        productID,
        qtyPlanned,
        requiredDate,
        woCount:          woByRun.get(rid) ?? 0,
        poCount:          poByRun.get(rid) ?? 0,
        status,
        runDate:          this.timeAgo(r.generatedAt ?? r.runDate),
        rawRunDate:       r.generatedAt ?? r.runDate ?? '',
        componentResults,
        errorMessage,
      };
    });

    // Sort newest first
    rows.sort((a, b) =>
      new Date(b.rawRunDate).getTime() - new Date(a.rawRunDate).getTime()
    );

    const completedRows = rows.filter(r => r.status === 'Completed');
    const lastRun       = completedRows[0] ?? null;

    return {
      rows,
      totalCount:     rows.length,
      completedCount: completedRows.length,
      failedCount:    rows.filter(r => r.status === 'Failed').length,
      lastRun,
    };
  }

  // MRP status enum: Pending=0, Running=1, Completed=2, Failed=3
  private resolveStatus(status: string | number): MrpRunRow['status'] {
    const s = (status ?? '').toString().toLowerCase();
    if (s === 'completed' || s === '2') return 'Completed';
    if (s === 'failed'    || s === '3') return 'Failed';
    if (s === 'running'   || s === '1') return 'Running';
    return 'Pending';
  }

  private fmtDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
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

  // Direct GET — planning API returns plain array
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[MrpRunsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }

  // Wrapped GET — unwraps { Data: [...] } envelope
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[MrpRunsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
