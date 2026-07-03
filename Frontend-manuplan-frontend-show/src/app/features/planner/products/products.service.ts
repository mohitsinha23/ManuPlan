import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTO ───────────────────────────────────────────────
export interface ProductDto {
  productID:     string;
  sku:           string;
  title:         string;
  description:   string;
  unitOfMeasure: string;
  productType:   string | number;  // backend returns enum as string or int
  status:        string | number;
  createdAt:     string;
  updatedAt:     string;
}

// ── Frontend view model ───────────────────────────────────────
export interface ProductRow {
  productID:    string;
  idShort:      string;       // last 4 chars of GUID — for display
  sku:          string;
  title:        string;
  description:  string;
  uom:          string;
  type:         'Finished' | 'Component' | 'Raw';
  typeVariant:  'info' | 'success' | 'warning';
  status:       'Active' | 'Inactive';
  createdAt:    string;       // timeAgo
  updatedAt:    string;
}

export interface ProductPageData {
  rows:           ProductRow[];
  totalCount:     number;
  finishedCount:  number;
  componentCount: number;
  rawCount:       number;
  activeCount:    number;
}

// ── Create / Update payload ───────────────────────────────────
export interface ProductCreatePayload {
  sku:           string;
  title:         string;
  description:   string;
  unitOfMeasure: string;
  productType:   number;   // 0=Finished, 1=Component, 2=Raw
}

// Update uses the same fields as create
export interface ProductUpdatePayload extends ProductCreatePayload {}

@Injectable({ providedIn: 'root' })
export class ProductsService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                       // true while fetch is in flight
  readonly error   = signal<string | null>(null);        // non-null shows the error banner
  readonly data    = signal<ProductPageData | null>(null); // assembled product page view model

  // ── Load all products ─────────────────────────────────────
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, [])
      .subscribe({
        next: products => {
          this.data.set(this.assemble(products));
          this.loading.set(false);
        },
        error: () => {
          this.error.set('Failed to load products.');
          this.loading.set(false);
        },
      });
  }

  // ── CRUD ──────────────────────────────────────────────────
  create(payload: ProductCreatePayload): Observable<any> {
    return this.http.post(`${this.api.products}/create`, payload);
  }

  update(productID: string, payload: ProductUpdatePayload): Observable<any> {
    return this.http.put(`${this.api.products}/update/${productID}`, payload);
  }

  delete(productID: string): Observable<any> {
    return this.http.delete(`${this.api.products}/delete/${productID}`);
  }

  // ── Assemble ──────────────────────────────────────────────

  // Maps raw DTOs to typed view models, then sorts by type then title
  private assemble(raw: ProductDto[]): ProductPageData {
    const rows: ProductRow[] = raw.map(p => {
      const type = this.resolveType(p.productType);
      return {
        productID:   p.productID,
        idShort:     p.productID.replace(/-/g, '').slice(-6).toUpperCase(), // last 6 chars for display
        sku:         p.sku ?? '—',
        title:       p.title ?? '—',
        description: p.description ?? '',
        uom:         p.unitOfMeasure ?? '—',
        type,
        typeVariant: this.typeVariant(type),
        status:      this.resolveStatus(p.status),
        createdAt:   this.timeAgo(p.createdAt),
        updatedAt:   this.timeAgo(p.updatedAt),
      };
    });

    // Sort: Finished → Component → Raw, then alphabetically
    const typeOrder = { Finished: 0, Component: 1, Raw: 2 };
    rows.sort((a, b) => {
      const diff = typeOrder[a.type] - typeOrder[b.type];
      return diff !== 0 ? diff : a.title.localeCompare(b.title);
    });

    return {
      rows,
      totalCount:     rows.length,
      finishedCount:  rows.filter(r => r.type === 'Finished').length,
      componentCount: rows.filter(r => r.type === 'Component').length,
      rawCount:       rows.filter(r => r.type === 'Raw').length,
      activeCount:    rows.filter(r => r.status === 'Active').length,
    };
  }

  // ProductType enum: Finished=0, Component=1, Raw=2 — handles string or number from backend
  private resolveType(t: string | number): 'Finished' | 'Component' | 'Raw' {
    const s = (t ?? '').toString().toLowerCase();
    if (s === 'finished'  || s === '0') return 'Finished';
    if (s === 'component' || s === '1') return 'Component';
    return 'Raw';
  }

  private resolveStatus(s: string | number): 'Active' | 'Inactive' {
    const v = (s ?? '').toString().toLowerCase();
    return v === 'inactive' || v === '1' ? 'Inactive' : 'Active';
  }

  private typeVariant(t: 'Finished' | 'Component' | 'Raw'): 'info' | 'success' | 'warning' {
    if (t === 'Finished')  return 'info';
    if (t === 'Component') return 'success';
    return 'warning';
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

  // Unwraps the { Data: [...] } envelope returned by this API
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[ProductsService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
