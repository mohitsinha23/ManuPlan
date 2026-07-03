import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { forkJoin, Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DEFAULT_CURRENCY, DEFAULT_LOCALE } from '../../shared/constants/common.constants';

// ── Backend enums (string converter on the API) ──────────────────
export type CostCenterType  = 'Production' | 'Service' | 'Support' | 'Administrative' | 'Auxiliary';
export type EntityStatus    = 'Active' | 'Inactive' | 'Archived';
export type CostType        = 'Material' | 'Labor' | 'Overhead' | 'Scrap';

// ── Cost Center DTOs ─────────────────────────────────────────────
export interface CostCenterDto {
  costCenterID: string;
  name:         string;
  type:         CostCenterType | string;
  glAccount:    string;
  status:       EntityStatus | string;
}

export interface CostCenterRow {
  costCenterID:    string;
  costCenterIDShort: string;
  name:            string;
  type:            CostCenterType;
  glAccount:       string;
  status:          EntityStatus;
}

export interface CostCenterPayload {
  name:      string;
  type:      CostCenterType;
  glAccount: string;
  status:    EntityStatus;
}

// ── Production Cost DTOs ─────────────────────────────────────────
export interface ProductionCostDto {
  costID:       string;
  woid:         string;
  materialCost: number;
  laborCost:    number;
  overheadCost: number;
  scrapCost:    number;
  totalCost:    number;
  calculatedAt: string;
}

export interface ProductionCostResponseDto extends ProductionCostDto {
  workOrderDetails: string;
}

export interface ProductionCostRow {
  costID:           string;
  costIDShort:      string;
  woid:             string;
  woidShort:        string;
  woProductTitle:   string;
  materialCost:     number;
  laborCost:        number;
  overheadCost:     number;
  scrapCost:        number;
  totalCost:        number;
  calculatedAt:     string;
  rawCalculatedAt:  string;
}

export interface ProductionCostPayload {
  woid:         string;
  materialCost: number;
  laborCost:    number;
  overheadCost: number;
  scrapCost:    number;
}

export interface ProductionCostUpdatePayload {
  materialCost: number;
  laborCost:    number;
  overheadCost: number;
  scrapCost:    number;
}

export interface RecalculatePayload {
  materialCost: number;
  laborCost:    number;
  overheadCost: number;
}

// ── Scrap Record DTOs ────────────────────────────────────────────
export interface ScrapRecordDto {
  scrapID:      string;
  woid:         string;
  productID:    string;
  qty:          number;
  reason:       string | null;
  recordedByFK: string;
  recordedAt:   string;
  costImpact:   number;
}

export interface ScrapRecordResponseDto extends ScrapRecordDto {
  productTitle:   string;
  recordedByName: string;
}

export interface ScrapRecordRow {
  scrapID:       string;
  scrapIDShort:  string;
  woid:          string;
  woidShort:     string;
  productID:     string;
  productTitle:  string;
  productSKU:    string;
  qty:           number;
  reason:        string;
  recordedByFK:  string;
  recordedAt:    string;
  rawRecordedAt: string;
  costImpact:    number;
}

export interface ScrapRecordCreatePayload {
  woid:         string;
  productID:    string;
  qty:          number;
  reason:       string | null;
  recordedByFK: string;
  costImpact:   number;
}

export interface ScrapRecordUpdatePayload {
  qty:        number;
  reason:     string | null;
  costImpact: number;
}

export interface ScrapSummaryByProductDto {
  productID:       string;
  totalQty:        number;
  totalCostImpact: number;
  recordCount:     number;
}

export interface ScrapSummaryByReasonDto {
  reason:          string;
  totalQty:        number;
  totalCostImpact: number;
  recordCount:     number;
}

// ── Costing Report DTOs ──────────────────────────────────────────
// Variance = planned (standard) cost vs actual cost; negative means under budget
export interface VarianceDto {
  woid:            string;
  standardCost:    number;
  actualCost:      number;
  variance:        number;
  variancePercent: number;
}

// GL export: each line represents a cost entry ready for posting to the General Ledger
export interface GLExportLineDto {
  woid:      string;
  glAccount: string;
  costType:  CostType | string;
  amount:    number;
  postedAt:  string;
}

// Scrap rate = total scrap cost / total production cost, expressed as a percentage
export interface ScrapRateDto {
  totalScrapCost:      number;
  totalProductionCost: number;
  scrapRatePercent:    number;
  from:                string | null;
  to:                  string | null;
}

export interface CostSummaryDto {
  from:               string | null;
  to:                 string | null;
  recordCount:        number;
  totalMaterialCost:  number;
  totalLaborCost:     number;
  totalOverheadCost:  number;
  totalScrapCost:     number;
  totalCost:          number;
}

// ── External lookups (from other modules) ────────────────────────
export interface ProductLite { productID: string; sku: string; title: string; }
export interface WorkOrderLite {
  woid:        string;
  productID:   string;
  productTitle?: string;
  status:      string;
  qtyPlanned?: number;
}

// ── Aggregated page snapshots ────────────────────────────────────
export interface CostCentersPageData {
  rows:          CostCenterRow[];
  totalCount:    number;
  activeCount:   number;
  inactiveCount: number;
  archivedCount: number;
}

export interface ProductionCostsPageData {
  rows:        ProductionCostRow[];
  totalCount:  number;
  totalSpend:  number;
  avgSpend:    number;
  // scrapShare = scrap cost as % of total spend — used for finance overview KPI
  scrapShare:  number;
  workOrders:  WorkOrderLite[];
}

export interface ScrapRecordsPageData {
  rows:        ScrapRecordRow[];
  totalCount:  number;
  totalQty:    number;
  totalImpact: number;
  workOrders:  WorkOrderLite[];
  products:    ProductLite[];
}

// ── Service ──────────────────────────────────────────────────────
// Singleton service managing all costing state via Angular signals
@Injectable({ providedIn: 'root' })
export class CostingService {

  private readonly http   = inject(HttpClient);
  private readonly base   = environment.api.costing;       // gateway → /manuplan/costing
  private readonly api    = environment.api;

  // ── Cost centers state signals ────────────────────────────────────────────
  readonly ccLoading = signal(false);
  readonly ccError   = signal<string | null>(null);
  readonly ccData    = signal<CostCentersPageData | null>(null);

  // ── Production cost state signals ─────────────────────────────────────────
  readonly pcLoading = signal(false);
  readonly pcError   = signal<string | null>(null);
  readonly pcData    = signal<ProductionCostsPageData | null>(null);

  // ── Scrap record state signals ────────────────────────────────────────────
  readonly srLoading = signal(false);
  readonly srError   = signal<string | null>(null);
  readonly srData    = signal<ScrapRecordsPageData | null>(null);

  // ── Cost Centers ─────────────────────────────────────────────────────────
  loadCostCenters(): void {
    this.ccLoading.set(true);
    this.ccError.set(null);

    this.safeGet<CostCenterDto[]>(`${this.base}/CostCenters`, []).subscribe({
      next: list => {
        const rows: CostCenterRow[] = (list ?? []).map(c => ({  // fallback if null
          costCenterID:     c.costCenterID,
          costCenterIDShort: this.shortId(c.costCenterID),
          name:             c.name ?? '—',
          type:             this.normEnum(c.type) as CostCenterType,
          glAccount:        c.glAccount ?? '—',
          status:           this.normStatus(c.status) as EntityStatus,
        }));
        rows.sort((a, b) => a.name.localeCompare(b.name));
        this.ccData.set({
          rows,
          totalCount:    rows.length,
          activeCount:   rows.filter(r => r.status === 'Active').length,
          inactiveCount: rows.filter(r => r.status === 'Inactive').length,
          archivedCount: rows.filter(r => r.status === 'Archived').length,
        });
        this.ccLoading.set(false);
      },
      error: () => { this.ccError.set('Failed to load cost centers.'); this.ccLoading.set(false); },
    });
  }

  createCostCenter(p: CostCenterPayload): Observable<any>           { return this.http.post(`${this.base}/CostCenters`, p); }
  updateCostCenter(id: string, p: CostCenterPayload): Observable<any> { return this.http.put(`${this.base}/CostCenters/${id}`, p); }
  deleteCostCenter(id: string): Observable<any>                       { return this.http.delete(`${this.base}/CostCenters/${id}`); }

  // ── Production Costs ──────────────────────────────────────────────────────
  // forkJoin fires all three requests in parallel then waits for all to complete
  loadProductionCosts(): void {
    this.pcLoading.set(true);
    this.pcError.set(null);

    forkJoin({
      costs:      this.safeGet<ProductionCostDto[]>(`${this.base}/ProductionCosts`, []),
      workOrders: this.safeGet<any[]>(`${this.api.work}/WorkOrder/GetAll`, []),
      products:   this.safeGetWrapped<any[]>(`${this.api.products}/all`, []),
    }).subscribe({
      next: ({ costs, workOrders, products }) => {
        const wos = this.normaliseWorkOrders(workOrders, products);
        const woMap = new Map(wos.map(w => [w.woid.toLowerCase(), w]));

        const rows: ProductionCostRow[] = (costs ?? []).map(c => {
          const wo = woMap.get(c.woid.toLowerCase());
          return {
            costID:          c.costID,
            costIDShort:     this.shortId(c.costID),
            woid:            c.woid,
            woidShort:       this.shortId(c.woid),
            woProductTitle:  wo?.productTitle ?? '—',    // safe navigation if null
            materialCost:    +c.materialCost,
            laborCost:       +c.laborCost,
            overheadCost:    +c.overheadCost,
            scrapCost:       +c.scrapCost,
            totalCost:       +c.totalCost,
            calculatedAt:    this.fmtDate(c.calculatedAt),
            rawCalculatedAt: c.calculatedAt,
          };
        });
        // Most recent cost records first
        rows.sort((a, b) => (a.rawCalculatedAt < b.rawCalculatedAt ? 1 : -1));

        const totalSpend = rows.reduce((s, r) => s + r.totalCost, 0);
        const totalScrap = rows.reduce((s, r) => s + r.scrapCost, 0);

        this.pcData.set({
          rows,
          totalCount:  rows.length,
          totalSpend,
          avgSpend:    rows.length ? totalSpend / rows.length : 0,
          scrapShare:  totalSpend > 0 ? (totalScrap / totalSpend) * 100 : 0,
          workOrders:  wos,
        });
        this.pcLoading.set(false);
      },
      error: () => { this.pcError.set('Failed to load production costs.'); this.pcLoading.set(false); },
    });
  }

  createProductionCost(p: ProductionCostPayload): Observable<any>             { return this.http.post(`${this.base}/ProductionCosts`, p); }
  updateProductionCost(id: string, p: ProductionCostUpdatePayload): Observable<any> { return this.http.put(`${this.base}/ProductionCosts/${id}`, p); }
  deleteProductionCost(id: string): Observable<any>                            { return this.http.delete(`${this.base}/ProductionCosts/${id}`); }
  recalculateProductionCost(woid: string, p: RecalculatePayload): Observable<any> { return this.http.post(`${this.base}/ProductionCosts/calculate/${woid}`, p); }
  setSalePrice(woid: string, salePrice: number, unitsProduced: number): Observable<any> {
    return this.http.post(`${this.base}/ProductionCosts/${woid}/sale-price`, { salePrice, unitsProduced });
  }

  // ── Scrap Records ─────────────────────────────────────────────────────────
  // Scrap record: a unit removed from production due to defect; costImpact = financial loss
  loadScrapRecords(): void {
    this.srLoading.set(true);
    this.srError.set(null);

    forkJoin({
      scraps:     this.safeGet<ScrapRecordDto[]>(`${this.base}/ScrapRecords`, []),
      workOrders: this.safeGet<any[]>(`${this.api.work}/WorkOrder/GetAll`, []),
      products:   this.safeGetWrapped<any[]>(`${this.api.products}/all`, []),
    }).subscribe({
      next: ({ scraps, workOrders, products }) => {
        const prodLite = this.normaliseProducts(products);
        const pMap = new Map(prodLite.map(p => [p.productID.toLowerCase(), p]));
        const wos = this.normaliseWorkOrders(workOrders, products);
        const woMap = new Map(wos.map(w => [w.woid.toLowerCase(), w]));

        const rows: ScrapRecordRow[] = (scraps ?? []).map(s => {
          const p = pMap.get((s.productID ?? '').toLowerCase());
          const w = woMap.get((s.woid ?? '').toLowerCase());
          return {
            scrapID:       s.scrapID,
            scrapIDShort:  this.shortId(s.scrapID),
            woid:          s.woid,
            woidShort:     this.shortId(s.woid),
            productID:     s.productID,
            productTitle:  p?.title ?? w?.productTitle ?? '—',  // safe navigation if null
            productSKU:    p?.sku ?? '—',                       // safe navigation if null
            qty:           +s.qty,
            reason:        s.reason && s.reason.trim() ? s.reason : '—',
            recordedByFK:  s.recordedByFK,
            recordedAt:    this.fmtDate(s.recordedAt),
            rawRecordedAt: s.recordedAt,
            costImpact:    +s.costImpact,
          };
        });
        rows.sort((a, b) => (a.rawRecordedAt < b.rawRecordedAt ? 1 : -1));

        this.srData.set({
          rows,
          totalCount:  rows.length,
          totalQty:    rows.reduce((s, r) => s + r.qty, 0),
          totalImpact: rows.reduce((s, r) => s + r.costImpact, 0),
          workOrders:  wos,
          products:    prodLite,
        });
        this.srLoading.set(false);
      },
      error: () => { this.srError.set('Failed to load scrap records.'); this.srLoading.set(false); },
    });
  }

  createScrapRecord(p: ScrapRecordCreatePayload): Observable<any>             { return this.http.post(`${this.base}/ScrapRecords`, p); }
  updateScrapRecord(id: string, p: ScrapRecordUpdatePayload): Observable<any> { return this.http.put(`${this.base}/ScrapRecords/${id}`, p); }
  deleteScrapRecord(id: string): Observable<any>                              { return this.http.delete(`${this.base}/ScrapRecords/${id}`); }

  scrapSummaryByProduct(from?: string, to?: string): Observable<ScrapSummaryByProductDto[]> {
    return this.safeGet<ScrapSummaryByProductDto[]>(`${this.base}/ScrapRecords/summary/by-product`, [], this.dateParams(from, to));
  }
  scrapSummaryByReason(from?: string, to?: string): Observable<ScrapSummaryByReasonDto[]> {
    return this.safeGet<ScrapSummaryByReasonDto[]>(`${this.base}/ScrapRecords/summary/by-reason`, [], this.dateParams(from, to));
  }

  // ── Costing Reports ───────────────────────────────────────────────────────
  // standardCost is the expected (planned) cost; the backend computes the variance
  variance(woid: string, standardCost: number): Observable<VarianceDto | null> {
    const params = new HttpParams().set('standardCost', String(standardCost));
    return this.http.get<VarianceDto>(`${this.base}/CostingReports/variance/${woid}`, { params }).pipe(
      catchError(() => of(null)),
    );
  }
  glExport(from?: string, to?: string): Observable<GLExportLineDto[]> {
    return this.safeGet<GLExportLineDto[]>(`${this.base}/CostingReports/gl-export`, [], this.dateParams(from, to));
  }
  scrapRate(from?: string, to?: string): Observable<ScrapRateDto | null> {
    const params = this.dateParams(from, to);
    return this.http.get<ScrapRateDto>(`${this.base}/CostingReports/scrap-rate`, { params }).pipe(catchError(() => of(null)));
  }
  costSummary(from?: string, to?: string): Observable<CostSummaryDto | null> {
    const params = this.dateParams(from, to);
    return this.http.get<CostSummaryDto>(`${this.base}/CostingReports/cost-summary`, { params }).pipe(catchError(() => of(null)));
  }

  // ── Utilities ─────────────────────────────────────────────────────────────
  // Formats a number as currency using the app locale/currency constants
  fmtMoney(v: number): string {
    if (v === null || v === undefined || isNaN(v)) return '—';
    return v.toLocaleString(DEFAULT_LOCALE, { style: 'currency', currency: DEFAULT_CURRENCY, minimumFractionDigits: 2 });
  }

  fmtNumber(v: number, frac = 2): string {
    if (v === null || v === undefined || isNaN(v)) return '—';
    return v.toLocaleString('en-US', { minimumFractionDigits: frac, maximumFractionDigits: frac });
  }

  fmtPct(v: number, frac = 1): string {
    if (v === null || v === undefined || isNaN(v)) return '—';
    return v.toFixed(frac) + '%';
  }

  // Returns the last 6 hex chars of a UUID — used for compact display IDs
  private shortId(id: string): string {
    return (id ?? '').replace(/-/g, '').slice(-6).toUpperCase();
  }

  private fmtDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  private normEnum(v: string | number | undefined): string {
    if (typeof v === 'string' && v) return v;
    return '—';
  }

  // Maps numeric enum values (0/1/2) or string variants to canonical EntityStatus
  private normStatus(v: string | number | undefined): EntityStatus {
    const s = (v ?? '').toString().toLowerCase();
    if (s === 'inactive' || s === '1') return 'Inactive';
    if (s === 'archived' || s === '2') return 'Archived';
    return 'Active';
  }

  private dateParams(from?: string, to?: string): HttpParams {
    let p = new HttpParams();
    if (from) p = p.set('from', from);
    if (to)   p = p.set('to', to);
    return p;
  }

  private normaliseProducts(products: any[]): ProductLite[] {
    return (products ?? []).map(p => ({
      productID: p.productID ?? p.ProductID,
      sku:       p.sku ?? p.SKU ?? '',
      title:     p.title ?? p.Title ?? '',
    })).filter(p => p.productID);
  }

  // Joins work orders with their product names; filters out rows missing a WOID
  private normaliseWorkOrders(workOrders: any[], products: any[]): WorkOrderLite[] {
    const pMap = new Map(this.normaliseProducts(products).map(p => [p.productID.toLowerCase(), p]));
    return (workOrders ?? []).map(w => {
      const productID = w.productID ?? w.ProductID ?? '';
      const product   = pMap.get((productID ?? '').toLowerCase());
      return {
        woid:         w.woid ?? w.WOID,
        productID,
        productTitle: product?.title ?? '—',   // safe navigation if null
        status:       (w.status ?? w.Status ?? '').toString(),
        qtyPlanned:   w.qtyPlanned ?? w.QtyPlanned,
      } as WorkOrderLite;
    }).filter(w => w.woid);
  }

  // ── HTTP helpers ──────────────────────────────────────────────────────────
  // Returns fallback value on any HTTP error; logs the status for debugging
  private safeGet<T>(url: string, fallback: T, params?: HttpParams): Observable<T> {
    return this.http.get<T>(url, params ? { params } : {}).pipe(
      catchError(err => {
        console.warn(`[CostingService] GET ${url} → ${err.status}`);
        return of(fallback);
      }),
    );
  }

  // Some endpoints wrap their array in { Data: [...] } — this unwraps it
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),  // safe navigation if null
      catchError(err => {
        console.warn(`[CostingService] GET ${url} → ${err.status}`);
        return of(fallback);
      }),
    );
  }
}
