import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

// BOM = Bill of Materials — defines components needed to produce one unit of a product
export interface BomLineDto {
  componentID:         string;
  qtyPer:              number;
  scrapFactor:         number;
  referenceDesignator: string | null;
}

export interface BomResponseDto {
  bomid:        string;
  productID:    string;
  productTitle: string;
  productSKU:   string;
  version:      string;
  lines:        BomLineDto[];
  effectiveFrom: string;
  status:       string | number;
  createdAt:    string;
}

export interface ProductDto {
  productID:   string;
  sku:         string;
  title:       string;
  productType: string | number;
  status:      string | number;
}

// ── Frontend view models ──────────────────────────────────────

export interface BomLineRow {
  componentID:   string;
  componentName: string;     // resolved from productMap
  componentSKU:  string;
  qtyPer:        number;
  scrapFactor:   number;
  scrapPct:      string;     // "5%" — pre-formatted for display
  refDesignator: string;     // board reference, e.g. "R1, C3"
}

export interface BomRow {
  bomID:         string;
  bomIDShort:    string;       // last 4 chars — for display
  productID:     string;
  productTitle:  string;
  productSKU:    string;
  version:       string;
  effectiveFrom: string;      // formatted date
  rawEffective:  string;      // ISO date for edit form
  status:        'Active' | 'Inactive' | 'Obsolete';
  statusNum:     0 | 1 | 2;
  lineCount:     number;
  lines:         BomLineRow[];
  createdAt:     string;       // timeAgo
}

export interface BomPageData {
  rows:          BomRow[];
  totalCount:    number;
  activeCount:   number;
  inactiveCount: number;
  obsoleteCount: number;
  products:      ProductDto[];   // for dropdowns in create/edit modal
}

export interface BomCreatePayload {
  productID:    string;
  version:      string;
  lines:        { componentID: string; qtyPer: number; scrapFactor: number; referenceDesignator: string | null }[];
  effectiveFrom: string;   // ISO datetime string
}

export interface BomStatusPayload {
  status: 0 | 1 | 2;
}

@Injectable({ providedIn: 'root' })
export class BomsService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                    // true while fetch is in flight
  readonly error   = signal<string | null>(null);     // non-null shows the error banner
  readonly data    = signal<BomPageData | null>(null); // assembled BOM page view model

  // Fetches BOMs and products in parallel, then assembles the page data
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      boms:     this.safeGetWrapped<BomResponseDto[]>(`${this.api.boms}/all`, []),
      products: this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
    }).subscribe({
      next: ({ boms, products }) => {
        this.data.set(this.assemble(boms, products));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load BOMs.');
        this.loading.set(false);
      },
    });
  }

  create(payload: BomCreatePayload): Observable<any> {
    return this.http.post(`${this.api.boms}/create`, payload);
  }

  update(bomID: string, payload: BomCreatePayload): Observable<any> {
    return this.http.put(`${this.api.boms}/update/${bomID}`, payload);
  }

  // PATCH used for status-only changes — avoids re-sending lines
  updateStatus(bomID: string, payload: BomStatusPayload): Observable<any> {
    return this.http.patch(`${this.api.boms}/status/${bomID}`, payload);
  }

  delete(bomID: string): Observable<any> {
    return this.http.delete(`${this.api.boms}/delete/${bomID}`);
  }

  private assemble(boms: BomResponseDto[], products: ProductDto[]): BomPageData {
    // productMap used to resolve component names and SKUs from productID
    const productMap = new Map(
      products.map(p => [p.productID.toLowerCase(), p])
    );

    const rows: BomRow[] = boms.map(b => {
      const statusNum  = this.resolveStatusNum(b.status);
      const statusLabel = (['Active', 'Inactive', 'Obsolete'] as const)[statusNum];

      const lines: BomLineRow[] = (b.lines ?? []).map(l => {
        const comp = productMap.get((l.componentID ?? '').toLowerCase());
        return {
          componentID:   l.componentID,
          componentName: comp?.title ?? `Component ${l.componentID.slice(-4).toUpperCase()}`,
          componentSKU:  comp?.sku ?? '—',
          qtyPer:        l.qtyPer,
          scrapFactor:   l.scrapFactor,
          // Convert decimal scrap factor to percentage string (0.05 → "5%")
          scrapPct:      l.scrapFactor > 0 ? `${(l.scrapFactor * 100).toFixed(0)}%` : '—',
          refDesignator: l.referenceDesignator || '—',
        };
      });

      return {
        bomID:         b.bomid,
        bomIDShort:    b.bomid.replace(/-/g, '').slice(-4).toUpperCase(),
        productID:     b.productID,
        productTitle:  b.productTitle || '—',
        productSKU:    b.productSKU || '—',
        version:       b.version,
        effectiveFrom: this.fmtDate(b.effectiveFrom),
        rawEffective:  b.effectiveFrom?.slice(0, 10) ?? '',
        status:        statusLabel,
        statusNum,
        lineCount:     lines.length,
        lines,
        createdAt:     this.timeAgo(b.createdAt),
      };
    });

    // Sort: Active first → Inactive → Obsolete, then by product name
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
    };
  }

  // BOMStatus enum: Active=0, Inactive=1, Obsolete=2 — handles both string and number
  private resolveStatusNum(s: string | number): 0 | 1 | 2 {
    const v = (s ?? '').toString().toLowerCase();
    if (v === 'inactive' || v === '1') return 1;
    if (v === 'obsolete' || v === '2') return 2;
    return 0;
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

  // Wrapped GET — unwraps { Data: [...] } envelope that the BOM and Product APIs return
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[BomsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
