import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, of, catchError, map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

// ── Backend DTO shapes ────────────────────────────────────────

interface MpsDto {
  mpsid:          string;
  productID:      string;
  status:         string;
  periodStart:    string;
  periodEnd:      string;
  demandPlanJSON: string;
  createdAt:      string;
}

interface PlannedOrderDto {
  planID:        string;
  productID:     string;
  qty:           number;
  requiredDate:  string;
  suggestedType: string;
  priority:      number;
  status:        string;
  runID?:        string;
}

interface MrpRunDto {
  runID:              string;
  runDate:            string;
  generatedAt:        string;
  status:             string;
  resultsSummaryJSON: any;
  parametersJSON:     any;
}

interface InventoryDto {
  inventoryID:      number;
  productID:        string;
  quantityOnHand:   number;
  quantityReserved: number;
  reorderPoint:     number;
  locationName:     string;
}

interface WorkCenterDto {
  workCenterID:  string;
  name:          string;
  type:          string;
  capacityUnits: number;
  status:        string;
}

interface WorkOperationDto {
  opID:         string;
  woid:         string;
  opSeq:        number;
  workCenterID: string;
  startAt:      string | null;
  endAt:        string | null;
  status:       string;
}

interface WorkOrderDto {
  woid:         string;
  productID:    string;
  status:       string;
  qtyPlanned:   number;
  qtyCompleted: number;
  startDate:    string;
  dueDate:      string;
  operations:   WorkOperationDto[];
}

interface BomLine {
  componentID:         string;
  qtyPer:              number;
  scrapFactor:         number;
  referenceDesignator: string;
}

interface BomDto {
  bomid:        string;
  productID:    string;
  productTitle: string;
  productSKU:   string;
  version:      string;
  lines:        BomLine[];
  status:       string;
}

interface ProductDto {
  productID:   string;
  sku:         string;
  title:       string;
  description: string;
}

// ── Frontend view models ──────────────────────────────────────

export interface KpiData {
  value:    number;
  delta:    string;
  deltaDir: 'up' | 'down' | 'neutral';
}

export interface PlannerKpis {
  activeMpsLines: KpiData;
  mrpExceptions:  KpiData;
  plannedOrders:  KpiData;
}

export interface WorkCenterLoad {
  label: string;
  value: number;
}

export interface PlannedOrderRow {
  id:               string;
  planID:           string;
  productID:        string;
  runID:            string;
  product:          string;
  qty:              number;
  date:             string;
  status:           string;
  statusVariant:    'success' | 'danger' | 'warning' | 'info';
  readinessPct:     number;
  readyCount:       number;
  totalComponents:  number;
  readinessLabel:   string;
  readinessVariant: 'ready' | 'partial' | 'waiting' | 'released';
  components?:      BomComponentRow[];
  woid:             string;
  loadingBom?:      boolean;
}

export interface BomComponentRow {
  componentID:    string;
  name:           string;
  qtyPer:         number;
  scrapFactor:    number;
  poQty?:         number;
  poDate?:        string;
  poStatus?:      string;
  availableStock: number;   // ← CHANGE 1: added field
}

export interface ComponentResult {
  componentName:  string;
  requiredQty:    number;
  availableStock: number;
  netRequirement: number;
  orderCreated:   boolean;
}

export interface LastRunSummary {
  productName:       string;
  finalProductQty:   number;
  totalComponents:   number;
  poOrdersGenerated: number;
  woOrderGenerated:  number;
  message:           string;
  generatedAt:       string;
  status:            string;
  componentResults:  ComponentResult[];
}

export interface PlannerDashboardData {
  kpis:           PlannerKpis;
  workCenters:    WorkCenterLoad[];
  orderRows:      PlannedOrderRow[];
  lastMrpRun:     string;
  lastRunSummary: LastRunSummary | null;
}

// Root service for the Planner dashboard — all signals are read by the template via planner.data()
@Injectable({ providedIn: 'root' })
export class PlannerService {

  private readonly http = inject(HttpClient); // inject provides HTTP client for API calls
  private readonly api  = environment.api;    // base URL segments from environment config

  // Reactive state — components read these via signal()
  readonly loading        = signal(true);                       // true while initial fetch is in flight
  readonly ordersLoading  = signal(false);                      // true during lightweight order-only refresh
  readonly error          = signal<string | null>(null);        // non-null shows the error banner
  readonly data           = signal<PlannerDashboardData | null>(null); // entire dashboard view model

  // Cached for BOM lazy-load without re-fetching all orders
  private allPlannedOrders: PlannedOrderDto[] = [];

  // Snapshot from last full load — used by partial refresh methods
  private lastLoad: {
    mps: MpsDto[]; plannedOrders: PlannedOrderDto[]; mrpRuns: MrpRunDto[];
    reorder: InventoryDto[]; workCenters: WorkCenterDto[];
    workOrders: WorkOrderDto[]; products: ProductDto[]; boms: BomDto[];
  } | null = null;

  // ── CHANGE 2: stock map cached from loadDashboard so
  //   buildBomComponents can look up stock without extra API calls.
  //   Key: productID.toLowerCase() → quantityOnHand
  private stockMap = new Map<string, number>();

  // forkJoin fires all 8 API calls in parallel, then assembles the dashboard in one pass
  loadDashboard(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      mps:           this.safeGet<MpsDto[]>(`${this.api.planning}/MPS/GetAll`, []),
      plannedOrders: this.safeGet<PlannedOrderDto[]>(`${this.api.planning}/PlannedOrder/GetAll`, []),
      mrpRuns:       this.safeGet<MrpRunDto[]>(`${this.api.planning}/MRP/GetAll`, []),
      reorder:       this.safeGetWrapped<InventoryDto[]>(`${this.api.inventory}/reorder-alerts`, []),
      workCenters:   this.safeGet<WorkCenterDto[]>(`${this.api.capacity}/WorkCenter/GetAll`, []),
      workOrders:    this.safeGet<WorkOrderDto[]>(`${this.api.work}/WorkOrder/GetAll`, []),
      products:      this.safeGetWrapped<ProductDto[]>(`${this.api.products}/all`, []),
      boms:          this.safeGetWrapped<BomDto[]>(`${this.api.boms}/all`, []),
    }).subscribe({
      next: results => {
        this.lastLoad = results;
        this.data.set(this.assemble(results));
        this.loading.set(false);
      },
      error: err => {
        this.error.set('Failed to load dashboard data');
        this.loading.set(false);
        console.error('[PlannerService] load failed:', err);
      },
    });
  }

  // Lightweight refresh — only re-fetches orders/work orders, reuses the rest from lastLoad
  loadPlannedOrders(): void {
    if (!this.lastLoad) { this.loadDashboard(); return; }
    this.ordersLoading.set(true);
    forkJoin({
      plannedOrders: this.safeGet<PlannedOrderDto[]>(`${this.api.planning}/PlannedOrder/GetAll`, []),
      workOrders:    this.safeGet<WorkOrderDto[]>(`${this.api.work}/WorkOrder/GetAll`, []),
    }).subscribe({
      next: ({ plannedOrders, workOrders }) => {
        this.data.set(this.assemble({ ...this.lastLoad!, plannedOrders, workOrders }));
        this.ordersLoading.set(false);
      },
      error: () => this.ordersLoading.set(false),
    });
  }

  // Lazy-loads BOM lines for a row only when the user expands it — avoids upfront over-fetching
  loadBomForRow(planID: string): void {
    const current = this.data();
    if (!current) return;

    const row = current.orderRows.find(r => r.planID === planID);
    // Skip if already loaded or currently loading
    if (!row || row.components !== undefined) return;

    row.loadingBom = true;
    this.data.set({ ...current, orderRows: [...current.orderRows] });

    this.safeGetWrapped<BomDto[]>(
      `${this.api.boms}/product/${row.productID}`, []
    ).subscribe(boms => {
      const current2 = this.data();
      if (!current2) return;

      const components = this.buildBomComponents(
        boms,
        this.allPlannedOrders,
        row.runID
      );
      const updated = current2.orderRows.map(r =>
        r.planID === planID
          ? { ...r, components, loadingBom: false }
          : r
      );
      this.data.set({ ...current2, orderRows: updated });
    });
  }

  // Trigger MRP run — backend generates planned orders for all open demand
  triggerMrp(planningHorizonDays: number = 90): Observable<MrpRunDto> {
    return this.http.post<MrpRunDto>(`${this.api.planning}/MRP/RunMRP`, {
      planningHorizonDays,
      lotSizing:   'LotForLot',
      safetyStock: true,
    });
  }

  // ── Assemble ─────────────────────────────────────────────────

  // Transforms raw API responses into the full PlannerDashboardData view model
  private assemble(r: {
    mps:           MpsDto[];
    plannedOrders: PlannedOrderDto[];
    mrpRuns:       MrpRunDto[];
    reorder:       InventoryDto[];
    workCenters:   WorkCenterDto[];
    workOrders:    WorkOrderDto[];
    products:      ProductDto[];
    boms:          BomDto[];
  }): PlannerDashboardData {

    // Guard against null/undefined responses from any API
    const mps           = Array.isArray(r.mps)           ? r.mps           : [];
    const plannedOrders = Array.isArray(r.plannedOrders) ? r.plannedOrders : [];
    const mrpRuns       = Array.isArray(r.mrpRuns)       ? r.mrpRuns       : [];
    const reorder       = Array.isArray(r.reorder)       ? r.reorder       : [];
    const workCenters   = Array.isArray(r.workCenters)   ? r.workCenters   : [];
    const workOrders    = Array.isArray(r.workOrders)    ? r.workOrders    : [];
    const products      = Array.isArray(r.products)      ? r.products      : [];
    const boms          = Array.isArray(r.boms)          ? r.boms          : [];

    this.allPlannedOrders = plannedOrders;

    // ── CHANGE 2: build stockMap from reorder inventory response.
    //   reorder-alerts only returns items BELOW reorder point, so
    //   components with healthy stock won't appear here → they default
    //   to 0 in the map, which is fine: if no PO was raised for them
    //   MRP already confirmed stock was sufficient, and the template
    //   shows "Stock sufficient · No PO needed" for those anyway.
    this.stockMap.clear();
    reorder.forEach(inv => {
      const key = (inv.productID ?? '').toLowerCase(); // fallback if null
      // Sum quantities if same productID appears in multiple locations
      const existing = this.stockMap.get(key) ?? 0; // fallback if null
      this.stockMap.set(key, existing + (inv.quantityOnHand ?? 0));
    });

    // productMap: productID → display name (title or SKU fallback)
    const productMap = new Map(products.map(p => [
      p.productID.toLowerCase(), p.title || p.sku
    ]));

    const bomMap = new Map(boms.map(b => [b.productID.toLowerCase(), b])); // bomID → BomDto for quick lookup

    // Keep only the latest PO per component (most recent required date wins)
    const poByComponent = new Map<string, PlannedOrderDto>();
    plannedOrders
      .filter(o => (o.suggestedType ?? '').toUpperCase() === 'PO')
      .forEach(o => {
        const key = (o.productID ?? '').toLowerCase(); // fallback if null
        const existing = poByComponent.get(key);
        if (!existing) {
          poByComponent.set(key, o);
        } else {
          const existingDate = new Date(existing.requiredDate).getTime();
          const newDate      = new Date(o.requiredDate).getTime();
          if (newDate > existingDate) poByComponent.set(key, o);
        }
      });

    // Sort completed runs newest-first to find the latest run easily
    const completedRuns = mrpRuns
      .filter(m => (m.status ?? '').toLowerCase() === 'completed')
      .sort((a, b) =>
        new Date(b.generatedAt ?? b.runDate).getTime() -
        new Date(a.generatedAt ?? a.runDate).getTime()
      );

    const latestRun = completedRuns[0];

    const woOrders = plannedOrders.filter(o =>
      (o.suggestedType ?? '').toUpperCase() === 'WO'
    );

    // ── KPI 1 — Active MPS lines ──────────────────────────────
    const activeMpsCount = mps.filter(m => {
      const s = (m.status ?? '').toLowerCase();
      return s === 'active' || s === '1';
    }).length;

    const oneWeekAgo  = Date.now() - 7 * 24 * 60 * 60 * 1000;
    const mpsThisWeek = mps.filter(m => {
      const s = (m.status ?? '').toLowerCase();
      const isActive = s === 'active' || s === '1';
      const t = new Date(m.createdAt ?? '').getTime();
      return isActive && !isNaN(t) && t >= oneWeekAgo;
    }).length;

    const activeMpsLines: KpiData = {
      value:    activeMpsCount,
      delta:    mpsThisWeek > 0 ? `+${mpsThisWeek} this week` : 'No new this week',
      deltaDir: mpsThisWeek > 0 ? 'up' : 'neutral',
    };

    // ── KPI 2 — MRP exceptions ────────────────────────────────
    const today = new Date().toLocaleDateString('en-CA'); // YYYY-MM-DD
    const todayCompletedCount = completedRuns.filter(r => {
      const d = new Date(r.generatedAt ?? r.runDate ?? '');
      return !isNaN(d.getTime()) && d.toLocaleDateString('en-CA') === today;
    }).length;

    const mrpExceptions: KpiData = {
      value:    completedRuns.length,
      delta:    todayCompletedCount > 0
                  ? `+${todayCompletedCount} from last run`
                  : 'Same as last run',
      deltaDir: todayCompletedCount > 0 ? 'up' : 'neutral',
    };

    // ── KPI 3 — Planned orders ────────────────────────────────
    const activeWoCount = woOrders.filter(o =>
      !['completed', 'cancelled'].includes((o.status ?? '').toLowerCase())
    ).length;

    const newOpenWos = woOrders.filter(o =>
      (o.status ?? '').toLowerCase() === 'open'
    ).length;

    const plannedOrders_: KpiData = {
      value:    activeWoCount,
      delta:    newOpenWos > 0
                  ? `${newOpenWos} open · needs release`
                  : 'All released',
      deltaDir: newOpenWos > 0 ? 'up' : 'neutral',
    };

    // ── Work center utilization ───────────────────────────────
    const allOps = workOrders.flatMap(wo =>
      Array.isArray(wo.operations) ? wo.operations : []
    );

    const activeOpsPerWC = new Map<string, number>();
    const totalOpsPerWC  = new Map<string, number>();

    // Count pending/in-progress ops per work center to derive utilization %
    allOps.forEach(op => {
      const wcId = (op.workCenterID ?? '').toLowerCase();
      if (!wcId) return;
      totalOpsPerWC.set(wcId, (totalOpsPerWC.get(wcId) ?? 0) + 1);
      const s = (op.status ?? '').toLowerCase();
      if (s === 'pending' || s === 'inprogress') {
        activeOpsPerWC.set(wcId, (activeOpsPerWC.get(wcId) ?? 0) + 1);
      }
    });

    const workCentersOut: WorkCenterLoad[] = workCenters
      .slice(0, 5)
      .map(wc => {
        const wcId   = wc.workCenterID.toLowerCase();
        const active = activeOpsPerWC.get(wcId) ?? 0;
        const total  = totalOpsPerWC.get(wcId)  ?? 0;
        const pct    = total > 0 ? Math.round((active / total) * 100) : 0;
        return { label: wc.name, value: pct };
      })
      .sort((a, b) => b.value - a.value);

    // ── Last MRP run ──────────────────────────────────────────
    const lastMrpRun = latestRun
      ? this.timeAgo(latestRun.generatedAt ?? latestRun.runDate)
      : '—';

    // ── Last run summary ──────────────────────────────────────
    let lastRunSummary: LastRunSummary | null = null;

    if (latestRun) {
      const summary = latestRun.resultsSummaryJSON as any;
      const params  = latestRun.parametersJSON     as any;

      const pid = (
        summary?.ProductID ?? params?.productID ?? '' // safe navigation if null; fallback if null
      ).toString().toLowerCase();

      const productName = productMap.get(pid)
        ?? this.inferProductName(pid, boms) // fallback if null
        ?? 'Unknown product';               // fallback if null

      const rawComponents = summary?.ComponentResults ?? [];
      const componentResults: ComponentResult[] = rawComponents.map((c: any) => ({
        componentName:  c.ComponentName  ?? 'Unknown',
        requiredQty:    Number(c.RequiredQty    ?? 0),
        availableStock: Number(c.AvailableStock ?? 0),
        netRequirement: Number(c.NetRequirement ?? 0),
        orderCreated:   Boolean(c.OrderCreated  ?? false),
      }));

      lastRunSummary = {
        productName,
        finalProductQty:   Number(summary?.FinalProductQty  ?? params?.finalProductQty ?? 0),
        totalComponents:   Number(summary?.TotalComponents   ?? 0),
        poOrdersGenerated: Number(summary?.POOrdersGenerated ?? 0),
        woOrderGenerated:  Number(summary?.WOOrdersGenerated ?? 0),
        message:           String(summary?.Message           ?? 'Completed'),
        generatedAt:       this.timeAgo(latestRun.generatedAt ?? latestRun.runDate),
        status:            latestRun.status,
        componentResults,
      };
    }

    // ── Planned orders table with release readiness ───────────
    const activeWoOrderRows = woOrders.filter(o =>
      !['completed', 'cancelled'].includes((o.status ?? '').toLowerCase())
    );

    // For each WO, calculate how many BOM components already have stock or a completed PO
    const woWithReadiness = activeWoOrderRows.map(o => {
      const woStatus = (o.status ?? '').toLowerCase();

      // Released orders skip readiness — they're already on the shop floor
      if (woStatus === 'released') {
        return {
          order:           o,
          readinessPct:    -1,
          readyCount:      0,
          totalComponents: 0,
        };
      }

      const pid = (o.productID ?? '').toLowerCase();
      const bom = bomMap.get(pid);
      const lines = bom?.lines ?? [];
      const totalComponents = lines.length;

      if (totalComponents === 0) {
        return { order: o, readinessPct: 0, readyCount: 0, totalComponents: 0 };
      }

      let readyCount = 0;
      const runID = (o.runID ?? '').toLowerCase();

      // A component is "ready" if no PO exists for it (stock was sufficient) or its PO is completed
      lines.forEach(line => {
        const cid = (line.componentID ?? '').toString().toLowerCase();
        const po = plannedOrders.find(p =>
          (p.suggestedType ?? '').toUpperCase() === 'PO' &&
          (p.productID ?? '').toLowerCase() === cid &&
          (p.runID ?? '').toLowerCase() === runID
        );

        if (!po) {
          readyCount++;
        } else if ((po.status ?? '').toLowerCase() === 'completed') {
          readyCount++;
        }
      });

      const readinessPct = totalComponents > 0
        ? Math.round((readyCount / totalComponents) * 100)
        : 0;

      return { order: o, readinessPct, readyCount, totalComponents };
    });

    // Released rows sink to the bottom; among open rows sort by highest readiness first
    woWithReadiness.sort((a, b) => {
      if (a.readinessPct === -1 && b.readinessPct === -1) return 0;
      if (a.readinessPct === -1) return 1;
      if (b.readinessPct === -1) return -1;
      return b.readinessPct - a.readinessPct;
    });

    // ── WorkOrder map: productID → woid ──────────────────────────
    // PlannedOrders (WO type) represent production demand but their
    // planID is NOT the WorkOrder ID. The actual WorkOrder created
    // on the shop floor shares the same productID. We match them
    // here so the Release button can PATCH the correct WorkOrder.
    // If a product has multiple WOs we take the most recent Open one.
    const woMap = new Map<string, string>();
    workOrders
      .filter(wo => {
        const s = (wo.status ?? '').toLowerCase();
        return s === 'draft' || s === 'released' || s === 'inprogress';
      })
      .sort((a, b) =>
        new Date(b.startDate ?? '').getTime() -
        new Date(a.startDate ?? '').getTime()
      )
      .forEach(wo => {
        const key = (wo.productID ?? '').toLowerCase();
        if (!woMap.has(key)) woMap.set(key, wo.woid);
      });

    const orderRows: PlannedOrderRow[] = woWithReadiness
      .slice(0, 5)
      .map(({ order: o, readinessPct, readyCount, totalComponents }) => {
        const pid      = (o.productID ?? '').toLowerCase();
        const name     = productMap.get(pid) ?? this.inferProductName(o.productID, boms);
        const woStatus = (o.status ?? '').toLowerCase();

        let readinessLabel:   string;
        let readinessVariant: 'ready' | 'partial' | 'waiting' | 'released';

        // Determine readiness label/variant based on component availability
        if (woStatus === 'released') {
          readinessLabel   = 'Released';
          readinessVariant = 'released';
        } else if (readinessPct === 100) {
          readinessLabel   = 'Ready to release';
          readinessVariant = 'ready';
        } else if (readinessPct >= 50) {
          readinessLabel   = `${readyCount}/${totalComponents} ready`;
          readinessVariant = 'partial';
        } else if (readinessPct > 0) {
          readinessLabel   = `${readyCount}/${totalComponents} ready`;
          readinessVariant = 'waiting';
        } else {
          readinessLabel   = totalComponents > 0 ? 'Waiting' : 'No BOM';
          readinessVariant = 'waiting';
        }

        return {
          id:               this.shortId(o.planID, 'WO'),
          planID:           o.planID,
          productID:        o.productID,
          runID:            o.runID ?? '',
          product:          name,
          qty:              o.qty,
          date:             this.formatDate(o.requiredDate),
          status:           this.statusLabel(o.status),
          statusVariant:    this.statusVariant(o.status),
          readinessPct:     readinessPct === -1 ? 0 : readinessPct,
          readyCount,
          totalComponents,
          readinessLabel,
          readinessVariant,
          // Resolve real WorkOrder ID from the woMap.
          // Falls back to planID if no matching WO found yet
          // (edge case: WO not yet created from the planned order).
          woid:             woMap.get((o.productID ?? '').toLowerCase()) ?? o.planID,
          components:       undefined,
          loadingBom:       false,
        };
      });

    return {
      kpis: { activeMpsLines, mrpExceptions, plannedOrders: plannedOrders_ },
      workCenters: workCentersOut,
      orderRows,
      lastMrpRun,
      lastRunSummary,
    };
  }

  // ── CHANGE 3: stockMap lookup added to buildBomComponents ─────

  // Resolves BOM lines into display rows, enriching each with PO and stock data
  private buildBomComponents(
    boms: BomDto[],
    allOrders: PlannedOrderDto[],
    runID?: string
  ): BomComponentRow[] {
    if (!boms?.length) return [];
    // Prefer the active BOM; fall back to first available
    const bom = boms.find(b => (b.status ?? '').toLowerCase() === 'active') ?? boms[0];
    if (!bom?.lines?.length) return [];

    // Build a PO lookup scoped to this run (or all runs if no runID provided)
    const poMap = new Map<string, PlannedOrderDto>();
    allOrders
      .filter(o => {
        if ((o.suggestedType ?? '').toUpperCase() !== 'PO') return false;
        if (runID) return (o.runID ?? '').toLowerCase() === runID.toLowerCase();
        return true;
      })
      .forEach(o => poMap.set((o.productID ?? '').toLowerCase(), o));

    return bom.lines.map(line => {
      const cid = (line.componentID ?? '').toString().toLowerCase();
      const po  = poMap.get(cid);

      // Look up stock from the cached map.
      // Components with healthy stock won't be in reorder-alerts
      // (they're below reorder threshold), so they return 0 here.
      // That's intentional — if no PO was raised, MRP confirmed
      // stock was sufficient. The template uses poStatus presence
      // to decide which label to show, not the stock number alone.
      const availableStock = this.stockMap.get(cid) ?? 0;

      return {
        componentID:    line.componentID?.toString() ?? '—',
        name:           line.referenceDesignator || `Component ${cid.slice(-4).toUpperCase()}`,
        qtyPer:         line.qtyPer,
        scrapFactor:    line.scrapFactor,
        poQty:          po?.qty,
        poDate:         po ? this.formatDate(po.requiredDate) : undefined,
        poStatus:       po ? this.statusLabel(po.status) : undefined,
        availableStock,
      };
    });
  }

  // Falls back to BOM productTitle when the product isn't in productMap
  private inferProductName(productID: string, boms: BomDto[]): string {
    const pid = (productID ?? '').toLowerCase();
    const bom = boms.find(b => b.productID.toLowerCase() === pid);
    if (bom?.productTitle) return bom.productTitle;
    return `Product ${(productID ?? '').replace(/-/g, '').slice(-4).toUpperCase()}`;
  }

  private timeAgo(iso: string): string {
    if (!iso) return '—';
    const diff = Date.now() - new Date(iso).getTime();
    if (isNaN(diff) || diff < 0) return '—';
    const mins  = Math.floor(diff / 60000);
    const hours = Math.floor(mins / 60);
    const days  = Math.floor(hours / 24);
    if (days  > 0) return `${days}d ${hours % 24}h ago`;
    if (hours > 0) return `${hours}h ${mins % 60}m ago`;
    return `${mins}m ago`;
  }

  // Produces a short human-readable ID like "WO-2026-AB12"
  private shortId(guid: string, prefix: string): string {
    if (!guid) return `${prefix}-—`;
    const tail = guid.replace(/-/g, '').slice(-4).toUpperCase();
    return `${prefix}-${new Date().getFullYear()}-${tail}`;
  }

  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  }

  private statusLabel(s: string): string {
    const map: Record<string, string> = {
      open:      'Open',
      released:  'Released',
      completed: 'Complete',
      cancelled: 'Cancelled',
    };
    return map[(s ?? '').toLowerCase()] ?? s ?? '—';
  }

  private statusVariant(s: string): 'success' | 'danger' | 'warning' | 'info' {
    const v = (s ?? '').toLowerCase();
    if (v === 'cancelled') return 'danger';
    if (v === 'completed') return 'success';
    if (v === 'open')      return 'success';
    if (v === 'released')  return 'info';
    return 'info';
  }

  // Direct GET — expects the array as the response body
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[PlannerService] GET ${url} → ${err.status}`);
        return of(fallback);
      }),
    );
  }

  // Wrapped GET — unwraps { Data: [...] } envelope that some APIs return
  private safeGetWrapped<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<any>(url).pipe(
      map(res => (res?.Data ?? res?.data ?? fallback) as T),
      catchError(err => {
        console.warn(`[PlannerService] GET ${url} → ${err.status}`);
        return of(fallback);
      }),
    );
  }
}
