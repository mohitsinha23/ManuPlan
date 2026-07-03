import { Injectable, inject, signal } from '@angular/core';
import { HttpClient }                 from '@angular/common/http';
import { forkJoin, of, catchError, map, Observable } from 'rxjs';
import { environment }                from '../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

interface MpsDto {
  mpsid:          string;
  productID:      string;
  status:         string | number;
  periodStart:    string;
  periodEnd:      string;
  demandPlanJSON: string;
  createdAt:      string;
  createdBy:      string;
}

interface ProductDto {
  productID:   string;
  sku:         string;
  title:       string;
  productType: string;
}

// ── Frontend view models ──────────────────────────────────────

// MPS = Master Production Schedule — weekly demand quantities for one product
export interface DemandPlan {
  week1: number;
  week2: number;
  week3: number;
  week4: number;
  total: number;  // sum of all 4 weeks
}

export interface MpsRow {
  mpsid:       string;
  mpsidShort:  string;          // last 4 chars of guid — for display
  productID:   string;
  product:     string;          // resolved product name
  periodStart: string;          // formatted "Jun 1"
  periodEnd:   string;          // formatted "Jun 28"
  periodRange: string;          // "Jun 1 → Jun 28"
  demand:      DemandPlan;
  status:      'Draft' | 'Active' | 'Closed';
  statusNum:   0 | 1 | 2;      // 0=Draft, 1=Active, 2=Closed
  createdAt:   string;          // timeAgo
  // raw dates for edit form
  rawPeriodStart: string;       // ISO date "2026-06-01"
  rawPeriodEnd:   string;
}

export interface MpsPageData {
  rows:         MpsRow[];
  activeCount:  number;
  draftCount:   number;
  closedCount:  number;
}

export interface MpsCreatePayload {
  productID:      string;
  periodStart:    string;   // "2026-06-01T00:00:00"
  periodEnd:      string;   // "2026-06-28T00:00:00" — Planner sets manually
  demandPlanJSON: string;   // '{"week1":30,"week2":40,"week3":40,"week4":30}'
}

export interface MpsUpdatePayload {
  periodStart:    string;
  periodEnd:      string;
  demandPlanJSON: string;
  status:         0 | 1 | 2;
}

// ── Service ───────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class MpsService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading  = signal(true);                    // true while API call is in flight
  readonly error    = signal<string | null>(null);     // non-null shows the error banner
  readonly data     = signal<MpsPageData | null>(null); // assembled MPS page view model
  // Cached for the product dropdown in create/edit modals
  readonly products = signal<ProductDto[]>([]);        // finished-goods products for dropdowns

  // ── Load dashboard data ───────────────────────────────────────
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      mps:      this.safeGet<MpsDto[]>(`${this.api.planning}/MPS/GetAll`, []),
      products: this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
    }).subscribe({
      next: ({ mps, products }) => {
        // Cache finished-goods products for the create/edit modal
        this.products.set(
          products.filter(p => {
            const t = (p.productType ?? '').toString().toLowerCase();
            return t === 'finished' || t === '0' || t === 'component' || t === '1';
          })
        );
        this.data.set(this.assemble(mps, products));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load MPS data.');
        this.loading.set(false);
      },
    });
  }

  // ── Create MPS ────────────────────────────────────────────────
  create(payload: MpsCreatePayload): Observable<any> {
    return this.http.post(`${this.api.planning}/MPS/Create`, payload);
  }

  // ── Update MPS (edit + status transitions) ────────────────────
  update(mpsid: string, payload: MpsUpdatePayload): Observable<any> {
    return this.http.put(`${this.api.planning}/MPS/Update/${mpsid}`, payload);
  }

  // ── Delete MPS (Admin only) ───────────────────────────────────
  delete(mpsid: string): Observable<any> {
    return this.http.delete(`${this.api.planning}/MPS/Delete/${mpsid}`);
  }

  // ── Helpers ───────────────────────────────────────────────────

  // Builds the DemandPlanJSON string from 4 week values
  buildDemandJson(w1: number, w2: number, w3: number, w4: number): string {
    return JSON.stringify({ week1: w1, week2: w2, week3: w3, week4: w4 });
  }

  // Validates that end > start — used in page component
  isValidPeriod(start: string, end: string): boolean {
    return !!start && !!end && new Date(end) > new Date(start); // !! converts to boolean
  }

  // Parses DemandPlanJSON safely — returns zero-filled plan on parse failure
  parseDemandPlan(json: string): DemandPlan {
    try {
      const parsed = JSON.parse(json ?? '{}');
      const w1 = Number(parsed.week1 ?? 0);
      const w2 = Number(parsed.week2 ?? 0);
      const w3 = Number(parsed.week3 ?? 0);
      const w4 = Number(parsed.week4 ?? 0);
      return { week1: w1, week2: w2, week3: w3, week4: w4, total: w1+w2+w3+w4 };
    } catch {
      return { week1: 0, week2: 0, week3: 0, week4: 0, total: 0 };
    }
  }

  // ── Assemble ──────────────────────────────────────────────────

  // Converts raw MPS DTOs into sorted, display-ready MpsRow objects
  private assemble(mps: MpsDto[], products: ProductDto[]): MpsPageData {
    const productMap = new Map(
      products.map(p => [p.productID.toLowerCase(), p.title || p.sku])
    );

    const rows: MpsRow[] = mps.map(m => {
      const statusNum  = this.resolveStatusNum(m.status);
      const statusLabel = (['Draft', 'Active', 'Closed'] as const)[statusNum];
      const demand      = this.parseDemandPlan(m.demandPlanJSON);

      const rawStart = m.periodStart?.slice(0, 10) ?? '';
      const rawEnd   = m.periodEnd?.slice(0, 10)   ?? '';

      return {
        mpsid:          m.mpsid,
        mpsidShort:     m.mpsid.replace(/-/g, '').slice(-4).toUpperCase(),
        productID:      m.productID,
        product:        productMap.get(m.productID?.toLowerCase()) ?? `Product ${m.productID?.slice(-4).toUpperCase()}`, // safe navigation if null; fallback if null
        periodStart:    this.fmtDate(m.periodStart),
        periodEnd:      this.fmtDate(m.periodEnd),
        periodRange:    `${this.fmtDate(m.periodStart)} → ${this.fmtDate(m.periodEnd)}`,
        demand,
        status:         statusLabel,
        statusNum,
        createdAt:      this.timeAgo(m.createdAt),
        rawPeriodStart: rawStart,
        rawPeriodEnd:   rawEnd,
      };
    });

    // Sort: Active first, then Draft, then Closed — within each group newest first
    const order = { Active: 0, Draft: 1, Closed: 2 };
    rows.sort((a, b) => {
      const statusDiff = order[a.status] - order[b.status];
      if (statusDiff !== 0) return statusDiff;
      return new Date(b.rawPeriodStart).getTime() - new Date(a.rawPeriodStart).getTime();
    });

    return {
      rows,
      activeCount: rows.filter(r => r.status === 'Active').length,
      draftCount:  rows.filter(r => r.status === 'Draft').length,
      closedCount: rows.filter(r => r.status === 'Closed').length,
    };
  }

  // MPSStatus enum: Draft=0, Active=1, Closed=2
  // Backend may return as number or string
  private resolveStatusNum(status: string | number): 0 | 1 | 2 {
    if (typeof status === 'number') return (status as 0|1|2);
    const s = (status ?? '').toString().toLowerCase();
    if (s === 'active' || s === '1') return 1;
    if (s === 'closed' || s === '2') return 2;
    return 0; // Draft default
  }

  private fmtDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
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

  // Direct GET — expects the array as the response body
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[MpsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }

  // Wrapped GET — unwraps { Data: [...] } envelope
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[MpsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
