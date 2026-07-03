import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  WorkExecutionService, WorkOrderRow, CreateWorkOrderDto, ProductLookupDto,
} from '../../../core/services/work-execution.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { InventoryService, BomConsumeLineDto, StockRow } from '../../inventory/inventory.service';
import { PlannedOrdersService } from '../../planner/planned-orders/planned-orders.service';
import { DEFAULT_GUID } from '../../../shared/constants/common.constants';
import {
  TablerIconComponent,
  IconClipboardList, IconSearch, IconRefresh, IconAlertTriangle,
  IconPlayerPlay, IconCheck, IconSend, IconPlus, IconPackages,
} from '@tabler/icons-angular';
import { Card } from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

type StatusFilter = 'All' | 'Draft' | 'Released' | 'In Progress' | 'Completed' | 'Cancelled';

interface CreateWoForm {
  productID:      string;
  bomVersion:     string;
  routingVersion: string;
  qtyPlanned:     number | null;
  startDate:      string;
  dueDate:        string;
}

@Component({
  selector: 'app-work-orders-page',
  standalone: true,
  templateUrl: './work-orders-page.html',
  styleUrl: './work-orders-page.scss',
  imports: [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
})
export class WorkOrdersPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(WorkExecutionService);   // work order API calls
  private readonly invSvc     = inject(InventoryService);       // BOM + stock queries
  private readonly planSvc    = inject(PlannedOrdersService);   // planned order lookup
  private readonly destroyRef = inject(DestroyRef);             // triggers cleanup on destroy
  private readonly toast      = inject(ToastService);           // show success/error toasts
  readonly auth               = inject(AuthService);            // current user + role

  readonly icons = {
    orders:   IconClipboardList,
    search:   IconSearch,
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    start:    IconPlayerPlay,
    complete: IconCheck,
    release:  IconSend,
    plus:     IconPlus,
    issue:    IconPackages,
  };

  readonly statuses: StatusFilter[] = ['All', 'Draft', 'Released', 'In Progress', 'Completed', 'Cancelled'];

  // ── State ────────────────────────────────────────────────────
  readonly allRows      = signal<WorkOrderRow[]>([]);    // full unfiltered list from API
  readonly isLoading    = signal(true);                  // shows spinner while fetching
  readonly errorMsg     = signal('');                    // displayed if fetch fails
  readonly search       = signal('');                    // text filter bound to search input
  readonly statusFilter = signal<StatusFilter>('All');   // status tab selection
  readonly currentPage  = signal(1);                     // active page number
  readonly pageSize     = signal(25);                    // rows per page
  // Set of WOIDs currently being updated — prevents duplicate status change requests
  readonly updatingIds  = signal(new Set<string>());

  // Product lookup (for name resolution + Create modal dropdown)
  readonly products    = signal<ProductLookupDto[]>([]);
  readonly productMap  = computed(() => {
    const map = new Map<string, ProductLookupDto>();
    for (const p of this.products()) map.set(p.productID, p);
    return map;
  });
  /** Products eligible for WO creation (Finished + Component only — not Raw) */
  readonly buildableProducts = computed(() =>
    this.products().filter(p => p.productType !== 'Raw')
  );

  // Create WO modal state
  readonly showCreate     = signal(false);  // controls modal visibility
  readonly isCreating     = signal(false);  // disables submit button while saving
  readonly createForm     = signal<CreateWoForm>(this.emptyForm());
  // planWarning = true when an open planned order exists for the selected product
  readonly planWarning    = signal(false);

  // ── Role check ───────────────────────────────────────────────
  // Admin + Supervisor + Operator can all change status (with different permissions)
  readonly canAct = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'supervisor' || r === 'operator';
  });

  readonly isOperator = computed(() =>
    (this.auth.role() ?? '').toLowerCase() === 'operator' // fallback if null
  );

  /** Admin + Planner can create work orders */
  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner';
  });

  /** Resolve productID to its title (with SKU). Returns short GUID if not found. */
  productLabel(productID: string): string {
    const p = this.productMap().get(productID);
    if (p) return `${p.title} (${p.sku})`;
    return productID ? productID.substring(0, 8).toUpperCase() : '—';
  }

  // ── Computed ────────────────────────────────────────────────
  readonly filtered = computed<WorkOrderRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.statusFilter();
    return this.allRows().filter(row => {
      if (s !== 'All' && row.status !== s) return false;
      if (q && !`${row.shortId} ${row.productID} ${row.woid}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize()))
  );

  readonly paged = computed<WorkOrderRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize();
    return this.filtered().slice(start, start + this.pageSize());
  });

  readonly totalCount   = computed(() => this.allRows().length);
  readonly shownCount   = computed(() => this.filtered().length);
  // overdue = past due date and not yet completed
  readonly overdueCount = computed(() => this.allRows().filter(r => r.overdue).length);

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    this.loadProducts();
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getWorkOrders().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
        this.currentPage.set(1);
      },
      error: () => {
        this.errorMsg.set('Failed to load work orders. Check if the WorkExecution service is running.');
        this.isLoading.set(false);
      },
    });
  }

  private loadProducts(): void {
    this.svc.getProductsForWO().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: list => this.products.set(list),
      // Silent failure — product names won't resolve but page still works
    });
  }

  // ── Create Work Order ─────────────────────────────────────────
  openCreate(): void {
    this.createForm.set(this.emptyForm());
    this.planWarning.set(false);
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isCreating()) return;
    this.showCreate.set(false);
  }

  // Check for an open planned order when product changes — warns planner about duplication
  onProductChange(productID: string): void {
    this.createForm.update(f => ({ ...f, productID }));
    this.planWarning.set(false);
    if (!productID) return;
    this.svc.hasOpenPlannedOrder(productID).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe(has => this.planWarning.set(has));
  }

  private emptyForm(): CreateWoForm {
    const today = new Date();
    const tomorrow = new Date(today); tomorrow.setDate(today.getDate() + 1);
    const dueIn30 = new Date(today); dueIn30.setDate(today.getDate() + 30);
    return {
      productID:      '',
      bomVersion:     'v1.0',
      routingVersion: 'v1.0',
      qtyPlanned:     null,
      startDate:      this.toDateInput(tomorrow),
      dueDate:        this.toDateInput(dueIn30),
    };
  }

  private toDateInput(d: Date): string {
    return d.toISOString().slice(0, 10); // format to YYYY-MM-DD for date inputs
  }

  isFormValid(): boolean {
    const f = this.createForm();
    if (!f.productID || !f.bomVersion || !f.routingVersion) return false;
    if (!f.qtyPlanned || f.qtyPlanned <= 0) return false;
    if (!f.startDate || !f.dueDate) return false;
    if (new Date(f.dueDate) <= new Date(f.startDate)) return false;
    return true;
  }

  submitCreate(): void {
    if (!this.isFormValid() || this.isCreating()) return;

    const f = this.createForm();
    const dto: CreateWorkOrderDto = {
      productID:      f.productID,
      bomVersion:     f.bomVersion,
      routingVersion: f.routingVersion,
      qtyPlanned:     f.qtyPlanned!,                              // non-null asserted after isFormValid
      startDate:      new Date(f.startDate).toISOString(),
      dueDate:        new Date(f.dueDate).toISOString(),
    };

    this.isCreating.set(true);
    this.svc.createWorkOrder(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success('Work order created successfully');
        this.isCreating.set(false);
        this.showCreate.set(false);
        this.fetch();
      },
      error: (err: any) => {
        this.isCreating.set(false);
        const msg = err?.error?.message  // safe navigation if null
                 ?? err?.error?.title    // fallback if null
                 ?? 'Failed to create work order. Check inputs and try again.';
        this.toast.error(msg);
      },
    });
  }

  // ── Status transitions ────────────────────────────────────────
  // Role-aware: Operator cannot Release (Draft→Released) — only Supervisor/Admin
  nextAction(status: string): { label: string; newStatus: string } | null {
    if (status === 'Draft' && !this.isOperator())
                              return { label: 'Release',  newStatus: 'Released'   };
    if (status === 'Released')    return { label: 'Start',    newStatus: 'InProgress' };
    if (status === 'In Progress') return { label: 'Complete', newStatus: 'Completed'  };
    return null;
  }

  changeStatus(wo: WorkOrderRow, newStatus: string): void {
    if (this.isUpdating(wo.woid)) return;

    const ids = new Set(this.updatingIds());
    ids.add(wo.woid);
    this.updatingIds.set(ids);

    this.svc.updateWorkOrderStatus(wo.woid, newStatus).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`Work order ${wo.shortId} updated to ${newStatus}`);
        this.removeUpdating(wo.woid);

        this.fetch();
      },
      error: () => {
        this.toast.error(`Failed to update ${wo.shortId}. Check Swagger for correct endpoint.`);
        this.removeUpdating(wo.woid);
      },
    });
  }

  isUpdating(woid: string): boolean {
    return this.updatingIds().has(woid);
  }

  private removeUpdating(woid: string): void {
    const ids = new Set(this.updatingIds());
    ids.delete(woid);
    this.updatingIds.set(ids);
  }

  resetFilters(): void {
    this.search.set('');
    this.statusFilter.set('All');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  trackByWoid(_: number, row: WorkOrderRow): string { return row.woid; }

  // ── Issue Materials ──────────────────────────────────────────────
  readonly showIssueModal   = signal(false);
  readonly issueLoading     = signal(false);
  readonly issueError       = signal<string | null>(null);
  readonly issueBomLines    = signal<(BomConsumeLineDto & { qty: number; available: number; sufficient: boolean })[]>([]);
  // issueHasShortage = true when at least one BOM component lacks sufficient stock
  readonly issueHasShortage = computed(() => this.issueBomLines().some(l => !l.sufficient));
  issueRow: WorkOrderRow | null = null;

  private readonly ISSUED_KEY = 'manuplan_issued_woids';
  // Persisted in localStorage so issued WOs survive page refresh within a session
  readonly issuedWoIds = signal<Set<string>>(
    new Set<string>(JSON.parse(localStorage.getItem('manuplan_issued_woids') ?? '[]')) // fallback if null
  );

  /** Only Supervisor, Admin, Material can issue materials */
  readonly canIssue = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'supervisor' || r === 'material';
  });

  /** True if materials already issued for this WO (session-tracked or status-implied) */
  materialsAlreadyIssued(wo: WorkOrderRow): boolean {
    if (this.issuedWoIds().has(wo.woid)) return true;
    // In Progress / Completed implies materials were issued
    const s = wo.status.toLowerCase();
    return s === 'in progress' || s === 'inprogress' || s === 'completed';
  }

  openIssueMaterials(wo: WorkOrderRow): void {
    this.issueRow = wo;
    this.issueError.set(null);
    this.issueBomLines.set([]);
    this.issueLoading.set(true);
    this.showIssueModal.set(true);

    forkJoin({
      lines: this.invSvc.getBomLinesForProduct(wo.productID),
      stock: this.invSvc.getStock(),
    }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: ({ lines, stock }) => {
        if (!lines.length) {
          this.issueError.set('No BOM found for this product. Cannot determine materials to consume.');
          this.issueLoading.set(false);
          return;
        }
        // Build location-aware availability map based on component type
        // Raw materials → Raw Material Store, Components → Component Store, Finished → FG Warehouse
        this.issueBomLines.set(lines.map(l => {
          const needed = +(l.quantity * wo.qtyPlanned).toFixed(4);

          // Determine correct location(s) based on component type
          let available = 0;
          const locName = (l.componentType ?? '').toLowerCase(); // safe navigation if null
          for (const s of stock) {
            const sLocName = s.locationName.toLowerCase();
            // Match location based on component type
            const isMatch =
              (locName.includes('raw') && sLocName.includes('raw')) ||
              (locName.includes('component') && (sLocName.includes('component') || sLocName.includes('wip'))) ||
              ((locName.includes('finished') || locName === '') && (sLocName.includes('finished') || sLocName.includes('fg')));

            if (s.productID === l.componentID && isMatch) {
              available += s.qty;
            }
          }

          return { ...l, qty: needed, available, sufficient: available >= needed };
        }));
        this.issueLoading.set(false);
      },
      error: () => {
        this.issueError.set('Failed to load BOM lines.');
        this.issueLoading.set(false);
      },
    });
  }

  closeIssueModal(): void {
    if (this.issueLoading()) return;
    this.showIssueModal.set(false);
    this.issueRow = null;
  }

  confirmIssueMaterials(): void {
    if (!this.issueRow || this.issueLoading()) return;
    this.issueLoading.set(true);
    this.issueError.set(null);

    const dto = {
      woid:          this.issueRow.woid,
      productID:     this.issueRow.productID,
      performedByFK: this.auth.user()?.userId ?? DEFAULT_GUID, // safe navigation if null / fallback if null
      bomLines:      this.issueBomLines().map(l => ({
        componentID:   l.componentID,
        quantity:      l.qty,
        componentType: l.componentType,
      })),
    };

    const issuedWoid = this.issueRow.woid;
    const issuedShortId = this.issueRow.shortId;
    this.invSvc.woConsume(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        // Persist issued WO to localStorage so the button stays disabled after reload
        this.issuedWoIds.update(s => {
          const next = new Set([...s, issuedWoid]);
          localStorage.setItem(this.ISSUED_KEY, JSON.stringify([...next]));
          return next;
        });
        this.toast.success(`Materials issued for ${issuedShortId} — inventory updated.`);
        this.issueLoading.set(false);
        this.showIssueModal.set(false);
        this.issueRow = null;
      },
      error: (err: any) => {
        this.issueLoading.set(false);
        this.issueError.set(
          err?.error?.detail ?? err?.error?.message ?? 'Failed to issue materials. Check inventory levels.' // safe navigation if null / fallback if null
        );
      },
    });
  }
}
