import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, catchError, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LOCATION_NAMES, DEFAULT_GUID, VARIANCE_LOW_THRESHOLD, SHORT_ID_PREFIX } from '../../shared/constants/common.constants';

// ── Raw DTOs from backend ──────────────────────────────────────────
// These interfaces mirror exactly what the backend JSON returns

export interface StockItemDto {
  inventoryID:      number;
  productID:        string;
  locationID:       number;
  locationName:     string;
  lotBatch:         string | null;
  quantityOnHand:   number;
  quantityReserved: number;
  reorderPoint:     number;
  lastUpdatedAt:    string;
}

/** Backend response shape — System.Text.Json camelCases public props.
 *  Enums serialize as ints by default (LocationType: 0=Warehouse, 1=Store, 2=WorkCenter;
 *  LocationStatus: 0=Active, 1=Inactive). */
export interface LocationDto {
  locationID:   number;
  name:         string;
  type:         number | string;
  addressJSON?: string | null;
  status:       number | string;
}

/** Backend MaterialMovementDto — see Manuplan.Inventory.Models.MaterialMovementDto.
 *  Reason enum: 0=WOIssue, 1=WOReturn, 2=Transfer, 3=Adjustment, 4=GoodsReceipt, 5=QualityHold
 *  Status enum: 0=Posted, 1=Reversed */
export interface MovementDto {
  moveID:           number;
  productID:        string;
  fromLocationID:   number | null;
  fromLocationName: string | null;
  toLocationID:     number | null;
  toLocationName:   string | null;
  lotBatch:         string;
  quantity:         number;
  performedByFK:    string;
  performedAt:      string;
  reason:           string;
  referenceID:      string | null;
  status:           number | string;   // backend sends "Posted"/"Reversed" (string) OR 0/1 (int)
}

/** Mirrors backend Manuplan.Inventory.Models.CycleCountDto.
 *  CountID/LocationID are integers; Status is serialized as a string
 *  ("Pending" | "Confirmed" | "Adjusted" | "Disputed") thanks to
 *  JsonStringEnumConverter in the Inventory module's Program.cs. */
export interface CycleCountDto {
  countID:           number;
  locationID:        number;
  locationName:      string;
  productID:         string;             // Guid
  lotBatch:          string | null;
  countedQty:        number;
  systemQty:         number;             // server-computed sum of QuantityOnHand
  countedAt:         string;
  performedByFK:     string;             // Guid of the user who performed the count
  discrepancy:       number;             // CountedQty - SystemQty
  status:            string;             // "Pending" | "Confirmed" | "Adjusted" | "Disputed"
  resolvedByFK:      string | null;      // Supervisor user GUID, null while Pending
  resolvedAt:        string | null;
  resolutionReason:  string | null;
  isResolved:        boolean;
}

/** Body for POST /cycle-counts/{id}/resolve — Supervisor-only endpoint. */
export interface ResolveCycleCountDto {
  action: 'Confirmed' | 'Adjusted' | 'Disputed';
  reason: string;
}

export interface StockAlertDto {
  alertID:        string;
  productID:      string;
  locationID:     number;
  locationName:   string;
  lotBatch:       string;
  alertType:      string;       // "Threshold" | "PORelease"
  status:         string;       // "Active" | "Resolved"
  requiredQuantity: number;
  currentStock:   number;
  stillNeeded:    number;
  sourceReference: string;
  poLineID:       string | null;
  createdAt:      string;
  resolvedAt:     string | null;
}

export interface LotThresholdDto {
  thresholdID:      number;
  productID:        string;
  locationID:       number;
  locationName:     string;
  lotBatch:         string;
  thresholdQuantity: number;
  isActive:         boolean;
  createdBy:        string;
  createdAt:        string;
  updatedAt:        string;
}

export interface CreateLotThresholdDto {
  productID:        string;
  locationID:       number;
  lotBatch:         string;
  thresholdQuantity: number;
  createdBy:        string;
}

// ── Frontend view models ──────────────────────────────────────────
// These are the shaped objects the components actually bind to

export interface StockRow {
  itemID:      number;
  productID:   string;
  shortPid:    string;
  locationID:  number;
  locationType: string;
  locationName: string;
  qty:         number;
  // qtyClass drives CSS colour coding: green=ok, yellow=low, red=zero
  qtyClass:    'qty-ok' | 'qty-low' | 'qty-zero';
  lotNumber:   string;
  lastUpdated: string;
  relativeTime: string;
}

export interface LocationRow {
  locationID:    number;
  name:          string;
  type:          number | string;
  typeLabel:     string;
  address:       string;
  status:        string;       // human-readable label
  statusVariant: 'success' | 'danger' | 'info';
}

export interface MovementRow {
  movementID:   string;
  shortId:      string;
  productID:    string;
  shortPid:     string;
  locationID:   string;
  locationName: string;
  lotBatch:     string;
  qty:          number;
  qtySign:      string;       // "+50" or "-10"
  isInbound:    boolean;
  reason:       string;
  reasonLabel:  string;
  reasonVariant: 'success' | 'danger' | 'warning' | 'info';
  referenceID:  string;
  timestamp:    string;
  relativeTime: string;
  isReversed:   boolean;
  statusLabel:  string;       // "Posted" | "Reversed"
}

export interface CycleCountRow {
  countID:     string;
  shortId:     string;
  productID:   string;
  shortPid:    string;
  locationID:  string;
  systemQty:   number;
  physicalQty: number;
  variance:    number;
  varianceClass: 'var-ok' | 'var-low' | 'var-high';
  status:      string;
  statusVariant: 'success' | 'warning' | 'info';
  countedAt:   string;
  countedBy:   string;
  // Resolution metadata — empty strings when still Pending.
  isResolved:       boolean;
  resolvedBy:       string;     // short USR-xxxxx label or '—'
  resolvedAt:       string;     // formatted date or '—'
  resolutionReason: string;     // raw text or ''
}

/** Backend LocationType enum: 0=Warehouse, 1=Store, 2=WorkCenter
 *  Backend LocationStatus enum: 0=Active, 1=Inactive
 *  These are serialized as numbers by ASP.NET (System.Text.Json default). */
export interface CreateLocationDto {
  name:         string;
  type:         number;   // 0=Warehouse, 1=Store, 2=WorkCenter
  addressJSON?: string;
  status:       number;   // 0=Active, 1=Inactive
}

/** Backend Manuplan.Inventory.Models.CreateCycleCountDto.
 *  PerformedByFK is set server-side from the JWT, Discrepancy is computed
 *  from inventory, Status defaults to Pending — none of those are sent here. */
export interface CreateCycleCountDto {
  productID:  string;            // Guid
  locationID: number;
  lotBatch?:  string | null;
  countedQty: number;
}

export interface ProductDropdownDto {
  productID:   string;
  title:       string;   // Product Name
  sku:         string;
  supplier?:   string | null;
  productType: string;
}

/** Backend POReceiptDto — see Manuplan.Inventory.Models.POReceiptDto.
 *  Backend auto-routes the goods to the location whose name contains "Raw Material",
 *  so locationID is NOT part of the request. lotBatch is REQUIRED. */
export interface PoReceiptDto {
  productID:     string;   // Guid string
  quantity:      number;   // decimal, must be > 0
  lotBatch:      string;   // required, non-empty
  performedByFK: string;   // Guid string of user
  supplierName?: string;
  referenceID?:  string;   // Guid string of PO reference (optional)
}

export interface InventorySummary {
  totalItems:     number;
  totalLocations: number;
  lowStockCount:  number;
  zeroStockCount: number;
}

export interface AlertRow {
  alertID:      string;
  shortId:      string;
  productID:    string;
  shortPid:     string;
  lotBatch:     string;
  alertType:    string;
  status:       string;
  required:     number;
  current:      number;
  stillNeeded:  number;
  progress:     number;      // percentage 0-100
  sourceRef:    string;
  createdAt:    string;
  relativeTime: string;
}

export interface BomConsumeLineDto {
  componentID:   string;
  quantity:      number;
  componentType: string;   // 'Raw' | 'Component'
}

// WO Consume = issue (deduct) BOM materials from inventory when a Work Order starts
export interface WoConsumeDto {
  woid:          string;
  productID:     string;
  performedByFK: string;
  bomLines:      BomConsumeLineDto[];
}

// ── Service ───────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' }) // singleton shared across the whole app
export class InventoryService {
  private readonly http            = inject(HttpClient);             // makes HTTP calls
  private readonly api             = environment.api.inventory;      // base URL for inventory endpoints
  private readonly stockAlertApi   = environment.api.stockAlerts;    // base URL for stock-alert endpoints
  private readonly lotThresholdApi = environment.api.lotThresholds;  // base URL for lot-threshold endpoints

  // ── Stock ────────────────────────────────────────────────────

  getStock(): Observable<StockRow[]> {
    return this.http.get<any>(`${this.api}`).pipe(
      map(res => {
        // Backend may wrap array in { data: [...] } — normalise to plain array
        const raw: StockItemDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw
          .slice()
          .sort((a, b) => (b.lastUpdatedAt ?? '').localeCompare(a.lastUpdatedAt ?? ''))
          .map(i => this.mapStock(i));
      }),
      catchError(err => {
        console.warn('[InventoryService] stock/all →', err.status);
        return of([]); // return empty array so the UI doesn't break
      })
    );
  }

  // ── Locations ────────────────────────────────────────────────

  getLocations(): Observable<LocationRow[]> {
    return this.http.get<any>(`${this.api}/locations`).pipe(
      map(res => {
        const raw: LocationDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(l => this.mapLocation(l));
      }),
      catchError(err => {
        console.warn('[InventoryService] locations/all →', err.status);
        return of([]);
      })
    );
  }

  createLocation(dto: CreateLocationDto): Observable<any> {
    return this.http.post(`${this.api}/locations`, dto);
  }

  // ── Movements ────────────────────────────────────────────────

  getMovements(): Observable<MovementRow[]> {
    return this.http.get<any>(`${this.api}/movements`).pipe(
      map(res => {
        const raw: MovementDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw
          .slice()
          .sort((a, b) => (b.performedAt ?? '').localeCompare(a.performedAt ?? ''))
          .map(m => this.mapMovement(m));
      }),
      catchError(err => {
        console.warn('[InventoryService] movements/all →', err.status);
        return of([]);
      })
    );
  }

  /** PO Receipt — adds goods to Raw Material Store */
  recordPoReceipt(dto: PoReceiptDto): Observable<any> {
    return this.http.post(`${this.api}/po-receipt`, dto);
  }

  /** Reverse (void) a movement → flips Status to Reversed.
   *  Used to manually lift a Quality Hold. Backend: PATCH movements/{id}/reverse */
  reverseMovement(moveId: string | number): Observable<any> {
    return this.http.patch(`${this.api}/movements/${moveId}/reverse`, {});
  }

  /** WO Issue — deducts BOM components from inventory when materials are issued to a Work Order */
  woConsume(dto: WoConsumeDto): Observable<any> {
    return this.http.post(`${this.api}/wo-consume`, dto);
  }

  /** WO Completion — adds finished/component product to FG Warehouse or Component Store */
  woCompletion(dto: { ProductID: string; QuantityProduced: number; LotBatch: string; ProductType?: string }): Observable<any> {
    return this.http.post(`${this.api}/wo-completion`, dto);
  }

  /** Fetch raw materials for PO Receipt dropdown */
  getRawMaterials(): Observable<ProductDropdownDto[]> {
    return this.http.get<any>(`${environment.api.products}/raw-materials`).pipe(
      map(res => {
        const raw: ProductDropdownDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw;
      }),
      catchError(err => {
        console.warn('[InventoryService] raw-materials →', err.status);
        return of([]);
      })
    );
  }

  /** Fetch BOM lines for a product (used by Issue Materials flow) */
  getBomLinesForProduct(productID: string): Observable<BomConsumeLineDto[]> {
    return this.http.get<any>(`${environment.api.boms}/all`).pipe(
      map(res => {
        const boms: any[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []);
        // Find the active BOM for this product; fall back to any BOM if none is active
        const bom = boms.find((b: any) =>
          (b.productID ?? b.ProductID ?? '').toLowerCase() === productID.toLowerCase()
          && (b.status === 'Active' || b.status === 0)
        ) ?? boms.find((b: any) =>
          (b.productID ?? b.ProductID ?? '').toLowerCase() === productID.toLowerCase()
        );
        if (!bom) return [];
        const lines: any[] = bom.lines ?? bom.Lines ?? [];
        return lines.map((l: any) => ({
          componentID:   l.componentID   ?? l.ComponentID   ?? '',
          quantity:      l.qtyPer        ?? l.QtyPer        ?? 0,
          componentType: l.componentType ?? l.ComponentType ?? 'Raw',
        }));
      }),
      catchError(() => of([]))
    );
  }

  // ── Cycle Counts ─────────────────────────────────────────────
  // Cycle count: periodic physical count of stock reconciled against the system quantity

  getCycleCounts(): Observable<CycleCountRow[]> {
    return this.http.get<any>(`${this.api}/cycle-counts`).pipe(
      map(res => {
        const raw: CycleCountDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(c => this.mapCycleCount(c));
      }),
      catchError(err => {
        console.warn('[InventoryService] cycle-counts/all →', err.status);
        return of([]);
      })
    );
  }

  createCycleCount(dto: CreateCycleCountDto): Observable<any> {
    return this.http.post(`${this.api}/cycle-counts`, dto);
  }

  /** Supervisor closes out a discrepancy. Backend enforces `Supervisor` role; Material/Admin get 403. */
  resolveCycleCount(id: number, dto: ResolveCycleCountDto): Observable<any> {
    return this.http.post(`${this.api}/cycle-counts/${id}/resolve`, dto);
  }

  // ── Stock Alerts ─────────────────────────────────────────────

  getStockAlerts(): Observable<AlertRow[]> {
    return this.http.get<any>(`${this.stockAlertApi}/active`).pipe(
      map(res => {
        const raw: StockAlertDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(a => this.mapStockAlert(a));
      }),
      catchError(err => {
        console.warn('[InventoryService] stock-alerts/active →', err.status);
        return of([]);
      })
    );
  }

  /** Mark an alert as Resolved (status change, record stays in DB) */
  resolveStockAlert(alertId: string, currentStock: number): Observable<any> {
    return this.http.put(`${this.stockAlertApi}/${alertId}`, {
      currentStock,
      status: 'Resolved',
    });
  }

  /** Permanently delete an alert */
  deleteStockAlert(alertId: string): Observable<any> {
    return this.http.delete(`${this.stockAlertApi}/${alertId}`);
  }

  // ── Lot Thresholds ───────────────────────────────────────────
  // Lot threshold: minimum qty for a specific lot-batch; triggers an alert when breached

  getLotThresholds(): Observable<LotThresholdDto[]> {
    return this.http.get<any>(`${this.lotThresholdApi}/active`).pipe(
      map(res => {
        const raw: LotThresholdDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw;
      }),
      catchError(err => {
        console.warn('[InventoryService] lot-thresholds/active →', err.status);
        return of([]);
      })
    );
  }

  createLotThreshold(dto: CreateLotThresholdDto): Observable<any> {
    return this.http.post(`${this.lotThresholdApi}`, dto);
  }

  updateLotThreshold(id: number, dto: { thresholdQuantity: number; isActive: boolean }): Observable<any> {
    return this.http.put(`${this.lotThresholdApi}/${id}`, dto);
  }

  deleteLotThreshold(id: number): Observable<any> {
    return this.http.delete(`${this.lotThresholdApi}/${id}`);
  }

  // ── Mapping ──────────────────────────────────────────────────
  // These private helpers convert raw backend DTOs into clean view-model rows

  private mapStock(i: StockItemDto): StockRow {
    return {
      itemID:       i.inventoryID,
      productID:    i.productID,
      shortPid:     this.shortId(i.productID, SHORT_ID_PREFIX.PRODUCT),
      locationID:   i.locationID,
      locationType: '',
      locationName: i.locationName ?? this.locationLabel(String(i.locationID)), // fallback if null
      qty:          i.quantityOnHand,
      // qty below reorderPoint = low stock; qty = 0 = zero stock
      qtyClass:     i.quantityOnHand <= 0 ? 'qty-zero' : i.quantityOnHand <= i.reorderPoint ? 'qty-low' : 'qty-ok',
      lotNumber:    i.lotBatch ?? '—',                   // fallback if null
      lastUpdated:  this.formatDate(i.lastUpdatedAt),
      relativeTime: this.relativeTime(i.lastUpdatedAt),
    };
  }

  private mapLocation(l: LocationDto): LocationRow {
    // Backend may return enum as number (0/1/2) or string ("Warehouse"/"Active")
    const typeNum = Number(l.type);
    let typeLabel: string;
    if (!isNaN(typeNum) && l.type !== null && l.type !== '') {
      typeLabel = ['Warehouse', 'Store', 'Work Center'][typeNum] ?? 'Unknown';
    } else {
      const t = String(l.type ?? '').toLowerCase().replace(/[\s_-]/g, '');
      typeLabel = t === 'warehouse' ? 'Warehouse'
                : t === 'store'     ? 'Store'
                : t === 'workcenter' ? 'Work Center'
                : String(l.type) || 'Unknown';
    }

    const statusNum = Number(l.status);
    let statusStr: string;
    let isActive: boolean;
    if (!isNaN(statusNum) && l.status !== null && l.status !== '') {
      statusStr = ['Active', 'Inactive'][statusNum] ?? 'Unknown';
      isActive  = statusNum === 0;
    } else {
      statusStr = String(l.status ?? '') || 'Unknown';
      isActive  = statusStr.toLowerCase() === 'active';
    }

    return {
      locationID:    l.locationID,
      name:          l.name,
      type:          l.type,
      typeLabel,
      address:       l.addressJSON ?? '',  // fallback if null
      status:        statusStr,
      statusVariant: isActive ? 'success' : 'danger',
    };
  }

  private mapMovement(m: MovementDto): MovementRow {
    const reasonStr = m.reason ?? 'Unknown';
    const inbound   = this.isInbound(reasonStr);
    // Display location: prefer destination, fall back to source
    const locId   = m.toLocationID   ?? m.fromLocationID   ?? 0;  // fallback if null
    const locName = m.toLocationName ?? m.fromLocationName ?? '—'; // fallback if null
    return {
      movementID:    String(m.moveID),
      shortId:       `${SHORT_ID_PREFIX.MOVEMENT}-${m.moveID}`,
      productID:     m.productID,
      shortPid:      this.shortId(m.productID, SHORT_ID_PREFIX.PRODUCT),
      locationID:    String(locId),
      locationName: locName,
      lotBatch:      m.lotBatch ?? '—',
      qty:           Math.abs(m.quantity),
      qtySign:       (inbound ? '+' : '−') + Math.abs(m.quantity),
      isInbound:     inbound,
      reason:        reasonStr,
      reasonLabel:   this.reasonLabel(reasonStr),
      reasonVariant: this.reasonVariant(reasonStr),
      referenceID:   m.referenceID ?? '—',
      timestamp:     this.formatDate(m.performedAt),
      relativeTime:  this.relativeTime(m.performedAt),
      isReversed:    this.isReversedStatus(m.status),
      statusLabel:   this.isReversedStatus(m.status) ? 'Reversed' : 'Posted',
    };
  }

  private mapCycleCount(c: CycleCountDto): CycleCountRow {
    const variance = c.discrepancy ?? (c.countedQty - c.systemQty);
    const absVar   = Math.abs(variance);
    const status   = (c.status ?? '').toLowerCase();
    return {
      countID:       String(c.countID),
      shortId:       `${SHORT_ID_PREFIX.CYCLE_COUNT}-${c.countID}`,
      productID:     c.productID,
      shortPid:      this.shortId(c.productID, SHORT_ID_PREFIX.PRODUCT),
      locationID:    String(c.locationID),
      systemQty:     c.systemQty,
      physicalQty:   c.countedQty,
      variance,
      varianceClass: absVar === 0 ? 'var-ok' : absVar < VARIANCE_LOW_THRESHOLD ? 'var-low' : 'var-high',
      // Zero variance while Pending means count matched — treat as Confirmed visually
      status:        (variance === 0 && status === 'pending') ? 'Confirmed' : c.status,
      statusVariant: (status === 'confirmed' || (variance === 0 && status === 'pending')) ? 'success'
                   : status === 'pending'   ? 'warning'
                   : 'info',                            // Adjusted / Disputed / unknown
      countedAt:     c.countedAt ? this.formatDate(c.countedAt) : '—',
      countedBy:     c.performedByFK && c.performedByFK !== DEFAULT_GUID
                     ? this.shortId(c.performedByFK, SHORT_ID_PREFIX.USER)
                     : '—',
      isResolved:       !!c.isResolved,                                       // converts to boolean
      resolvedBy:       c.resolvedByFK ? this.shortId(c.resolvedByFK, SHORT_ID_PREFIX.USER) : '—', // safe navigation if null
      resolvedAt:       c.resolvedAt ? this.formatDate(c.resolvedAt) : '—',   // safe navigation if null
      resolutionReason: c.resolutionReason ?? '',                              // fallback if null
    };
  }

  private mapStockAlert(a: StockAlertDto): AlertRow {
    // progress = how close current stock is to meeting the required quantity (0–100%)
    const progress = a.requiredQuantity > 0
      ? Math.min(100, Math.max(0, (a.currentStock / a.requiredQuantity) * 100))
      : 0;
    return {
      alertID:      a.alertID,
      shortId:      `${SHORT_ID_PREFIX.ALERT}-${a.alertID.slice(-6).toUpperCase()}`,
      productID:    a.productID,
      shortPid:     this.shortId(a.productID, SHORT_ID_PREFIX.PRODUCT),
      lotBatch:     a.lotBatch ?? '—',             // fallback if null
      alertType:    a.alertType ?? 'Threshold',    // fallback if null
      status:       a.status ?? 'Active',          // fallback if null
      required:     a.requiredQuantity,
      current:      a.currentStock,
      stillNeeded:  a.stillNeeded,
      progress,
      sourceRef:    a.sourceReference ?? '—',      // fallback if null
      createdAt:    this.formatDate(a.createdAt),
      relativeTime: this.relativeTime(a.createdAt),
    };
  }

  // ── Shared helpers ───────────────────────────────────────────

  // Counts unique locations across all stock rows for the dashboard KPI
  buildSummary(rows: StockRow[]): InventorySummary {
    const locs = new Set(rows.map(r => r.locationID));
    return {
      totalItems:     rows.length,
      totalLocations: locs.size,
      lowStockCount:  rows.filter(r => r.qtyClass === 'qty-low').length,
      zeroStockCount: rows.filter(r => r.qtyClass === 'qty-zero').length,
    };
  }

  private locationLabel(id: string): string {
    const lc = (id ?? '').toLowerCase();
    if (lc.includes('raw'))       return LOCATION_NAMES.RAW_MATERIAL;
    if (lc.includes('component')) return LOCATION_NAMES.COMPONENT;
    if (lc.includes('fg') || lc.includes('finished')) return LOCATION_NAMES.FG_WAREHOUSE;
    if (lc.includes('scrap'))     return LOCATION_NAMES.SCRAP;
    if (lc.includes('qa') || lc.includes('hold')) return LOCATION_NAMES.QA_HOLD;
    return id || '—';
  }

  locationTypeLabel(type: string): string {
    const map: Record<string, string> = {
      rawmaterialstore:   LOCATION_NAMES.RAW_MATERIAL,
      componentstore:     LOCATION_NAMES.COMPONENT,
      fgwarehouse:        LOCATION_NAMES.FG_WAREHOUSE,
      scrapzone:          LOCATION_NAMES.SCRAP,
      qahold:             LOCATION_NAMES.QA_HOLD,
      rawmaterial:        LOCATION_NAMES.RAW_MATERIAL,
      component:          LOCATION_NAMES.COMPONENT,
      finishedgoods:      LOCATION_NAMES.FG_WAREHOUSE,
    };
    return map[(type ?? '').toLowerCase().replace(/\s/g, '')] ?? type ?? '—'; // fallback if null
  }

  /** Movement status arrives as "Reversed"/"Posted" (string) or 1/0 (int) depending on serializer. */
  private isReversedStatus(status: number | string): boolean {
    return status === 1 || String(status).toLowerCase() === 'reversed';
  }

  /** Backend reasons: WOIssue, WOReturn, Transfer, Adjustment, GoodsReceipt, QualityHold */
  private isInbound(reason: string): boolean {
    const r = (reason ?? '').toLowerCase();
    return r === 'goodsreceipt' || r === 'woreturn' || r === 'wocompletion';
  }

  private reasonLabel(reason: string): string {
    const map: Record<string, string> = {
      woissue:      'WO Issue',
      woreturn:     'WO Return',
      wocompletion: 'WO Completion',
      transfer:     'Transfer',
      adjustment:   'Adjustment',
      goodsreceipt: 'PO Receipt',
      qualityhold:  'Quality Hold',
    };
    return map[(reason ?? '').toLowerCase()] ?? reason ?? '—'; // fallback if null
  }

  private reasonVariant(reason: string): 'success' | 'danger' | 'warning' | 'info' {
    const r = (reason ?? '').toLowerCase();
    if (r === 'goodsreceipt' || r === 'woreturn')   return 'success';
    if (r === 'qualityhold')                         return 'danger';
    if (r === 'woissue')                             return 'warning';
    if (r === 'adjustment' || r === 'transfer')      return 'info';
    return 'info';
  }

  // Generates a short human-readable ID from the last 6 chars of a GUID
  private shortId(guid: string, prefix: string): string {
    if (!guid) return `${prefix}-—`;
    return `${prefix}-${guid.replace(/-/g, '').slice(-6).toUpperCase()}`;
  }

  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  private relativeTime(iso: string): string {
    try {
      const diff = Date.now() - new Date(iso).getTime();
      const mins = Math.floor(diff / 60000);
      if (mins < 1)  return 'just now';
      if (mins < 60) return `${mins}m ago`;
      const hrs = Math.floor(mins / 60);
      if (hrs < 24)  return `${hrs}h ago`;
      return `${Math.floor(hrs / 24)}d ago`;
    } catch { return '—'; }
  }
}
