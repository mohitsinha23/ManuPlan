import { Injectable, inject, signal } from '@angular/core';
import { HttpClient }                 from '@angular/common/http';
import { forkJoin, of, catchError, map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

interface PlannedOrderDto {
  planID:        string;
  productID:     string;
  qty:           number;
  requiredDate:  string;
  suggestedType: string;   // 'WO' | 'PO'
  priority:      number;
  status:        string;   // 'Open' | 'Released' | 'Completed' | 'Cancelled'
  runID:         string;
}

interface ProductDto {
  productID: string;
  sku:       string;
  title:     string;
}

// ── Frontend view models ──────────────────────────────────────

// PO = Purchase Order — a planned order for a raw/component from a supplier
export interface PoRow {
  planID:       string;
  planIDShort:  string;
  productID:    string;
  product:      string;
  qty:          number;
  requiredDate: string;
  priority:     number;
  status:       string;
  statusVariant: 'success' | 'info' | 'warning' | 'danger';
}

// WoGroup groups one WO with all its component POs under the same runID
export interface WoGroup {
  runID:        string;
  runIDShort:   string;
  planID:       string;        // WO's own planID — for status update
  productID:    string;
  product:      string;        // finished goods name
  qty:          number;
  requiredDate: string;
  status:       string;
  statusVariant: 'success' | 'info' | 'warning' | 'danger';
  poCount:      number;
  pos:          PoRow[];       // all POs for this run
}

export interface PlannedOrdersPageData {
  groups:         WoGroup[];
  totalGroups:    number;   // all groups before filter
  hiddenCount:    number;   // how many are hidden (completed/cancelled)
  totalWo:        number;
  totalPo:        number;
  openCount:      number;
  releasedCount:  number;
}

// ── Service ───────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class PlannedOrdersService {

  // Controls whether Completed/Cancelled groups are visible
  readonly showAll = signal(false); // toggled by the "Show completed" button

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;   // base URL segments from environment config

  readonly loading = signal(true);                             // true while fetch is in flight
  readonly error   = signal<string | null>(null);              // non-null shows the error banner
  readonly data    = signal<PlannedOrdersPageData | null>(null); // assembled groups view model

  // Loads all planned orders and product names in parallel
  loadPage(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      orders:   this.safeGet<PlannedOrderDto[]>(`${this.api.planning}/PlannedOrder/GetAll`, []),
      products: this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
    }).subscribe({
      next: ({ orders, products }) => {
        this.data.set(this.assemble(orders, products));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load planned orders.');
        this.loading.set(false);
      },
    });
  }

  // Update status of any planned order (WO or PO) — used for Release, Complete, Cancel
  updateStatus(planID: string, status: string, priority: number): Observable<any> {
    return this.http.put(
      `${this.api.planning}/PlannedOrder/UpdateStatus/${planID}`,
      { status, priority }
    );
  }

  // ── Assemble ──────────────────────────────────────────────────
  private assemble(
    orders:   PlannedOrderDto[],
    products: ProductDto[]
  ): PlannedOrdersPageData {

    const productMap = new Map(
      products.map(p => [p.productID.toLowerCase(), p.title || p.sku])
    );

    // Separate WOs and POs — each MRP run produces one WO and several POs
    const woOrders = orders.filter(o =>
      (o.suggestedType ?? '').toUpperCase() === 'WO'
    );
    const poOrders = orders.filter(o =>
      (o.suggestedType ?? '').toUpperCase() === 'PO'
    );

    // Group POs by runID so each WoGroup can include its component POs
    const poByRun = new Map<string, PlannedOrderDto[]>();
    poOrders.forEach(o => {
      const rid = (o.runID ?? '').toLowerCase();
      if (!rid) return;
      if (!poByRun.has(rid)) poByRun.set(rid, []);
      poByRun.get(rid)!.push(o);
    });

    // Build WoGroup for each WO — attaches all POs sharing the same runID
    const groups: WoGroup[] = woOrders.map(wo => {
      const rid  = (wo.runID ?? '').toLowerCase();
      const pid  = (wo.productID ?? '').toLowerCase();
      const pos  = (poByRun.get(rid) ?? []).map(po => this.buildPoRow(po, productMap));

      return {
        runID:        wo.runID,
        runIDShort:   wo.runID.replace(/-/g, '').slice(-4).toUpperCase(),
        planID:       wo.planID,
        productID:    wo.productID,
        product:      productMap.get(pid) ?? `Product ${wo.productID.slice(-4).toUpperCase()}`, // fallback if null
        qty:          wo.qty,
        requiredDate: this.fmtDate(wo.requiredDate),
        status:       wo.status,
        statusVariant: this.statusVariant(wo.status),
        poCount:      pos.length,
        pos,
      };
    });

    // Sort: Open first → Released → others, then by required date
    const statusOrder: Record<string, number> = {
      open: 0, released: 1, completed: 2, cancelled: 3
    };
    groups.sort((a, b) => {
      const sa = statusOrder[(a.status ?? '').toLowerCase()] ?? 9;
      const sb = statusOrder[(b.status ?? '').toLowerCase()] ?? 9;
      if (sa !== sb) return sa - sb;
      return new Date(a.requiredDate).getTime() - new Date(b.requiredDate).getTime();
    });

    const allStatuses = orders.map(o => (o.status ?? '').toLowerCase());

    // Layer 1 — default filter: hide Completed + Cancelled WO groups
    // Planner toggles showAll() to see history
    const visibleGroups = this.showAll()
      ? groups
      : groups.filter(g => {
          const s = (g.status ?? '').toLowerCase();
          return s !== 'completed' && s !== 'cancelled';
        });

    return {
      groups:        visibleGroups,
      totalGroups:   groups.length,           // total before filter
      hiddenCount:   groups.length - visibleGroups.length,
      totalWo:       woOrders.length,
      totalPo:       poOrders.length,
      openCount:     allStatuses.filter(s => s === 'open').length,
      releasedCount: allStatuses.filter(s => s === 'released').length,
    };
  }

  private buildPoRow(po: PlannedOrderDto, productMap: Map<string, string>): PoRow {
    const pid = (po.productID ?? '').toLowerCase();
    return {
      planID:       po.planID,
      planIDShort:  po.planID.replace(/-/g, '').slice(-4).toUpperCase(),
      productID:    po.productID,
      product:      productMap.get(pid) ?? `Component ${po.productID.slice(-4).toUpperCase()}`,
      qty:          po.qty,
      requiredDate: this.fmtDate(po.requiredDate),
      priority:     po.priority,
      status:       po.status,
      statusVariant: this.statusVariant(po.status),
    };
  }

  private statusVariant(s: string): 'success' | 'info' | 'warning' | 'danger' {
    const v = (s ?? '').toLowerCase();
    if (v === 'open')      return 'success';
    if (v === 'released')  return 'info';
    if (v === 'completed') return 'warning';
    if (v === 'cancelled') return 'danger';
    return 'info';
  }

  private fmtDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  }

  // Direct GET — planning API returns plain array
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[PlannedOrdersService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }

  // Wrapped GET — unwraps { Data: [...] } envelope
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[PlannedOrdersService] GET ${url} → ${err.status}`);
        return of(fallback);
      })
    );
  }
}
