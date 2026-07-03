import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  CostingService, ProductionCostRow, ProductionCostPayload,
  ProductionCostUpdatePayload, RecalculatePayload, WorkOrderLite,
} from '../costing.service';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconEdit, IconTrash, IconRefresh,
  IconX, IconCheck, IconAlertCircle, IconCoin, IconCalculator,
  IconTag,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

// 'recalc' mode re-calculates total cost from the given components (server does the math)
type ModalMode = 'create' | 'edit' | 'recalc';

@Component({
  selector:    'app-production-costs-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, TranslocoModule],
  templateUrl: './production-costs-page.html',
  styleUrl:    './production-costs-page.scss',
})
export class ProductionCostsPage implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc  = inject(CostingService);  // costing data service (signals)
  readonly auth = inject(AuthService);     // current user role

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconRefresh  = IconRefresh;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconAlert    = IconAlertCircle;
  readonly iconCoin     = IconCoin;
  readonly iconRecalc   = IconCalculator;
  readonly iconTag      = IconTag;

  // ── Search & filter signals ───────────────────────────────────────────────
  searchQuery = signal('');

  filteredRows = computed(() => {
    const rows = this.svc.pcData()?.rows ?? [];  // safe navigation if null
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return rows;
    return rows.filter(r =>
      r.costIDShort.toLowerCase().includes(q)
      || r.woidShort.toLowerCase().includes(q)
      || r.woProductTitle.toLowerCase().includes(q));
  });

  // ── Modal state signals ───────────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);
  editRow: ProductionCostRow | null = null;

  // Form fields prefixed 'f' to distinguish from display signals
  fWOID:         string = '';
  fMaterialCost: number = 0;
  fLaborCost:    number = 0;
  fOverheadCost: number = 0;
  fScrapCost:    number = 0;

  // ── Sale Price modal state ────────────────────────────────────────────────
  showSalePriceModal  = signal(false);
  salePriceRow: ProductionCostRow | null = null;
  fSalePrice:      number = 0;
  fUnitsProduced:  number = 0;
  salePriceLoading = signal(false);
  salePriceError   = signal<string | null>(null);

  openSetSalePrice(row: ProductionCostRow): void {
    this.salePriceRow     = row;
    this.fSalePrice       = 0;
    this.fUnitsProduced   = 0;
    this.salePriceError.set(null);
    this.showSalePriceModal.set(true);
  }

  closeSalePriceModal(): void {
    if (this.salePriceLoading()) return;
    this.showSalePriceModal.set(false);
    this.salePriceRow = null;
  }

  onSubmitSalePrice(): void {
    if (!this.salePriceRow) return;
    if (this.fSalePrice <= 0)      { this.salePriceError.set('Sale price must be greater than 0.'); return; }
    if (this.fUnitsProduced <= 0)  { this.salePriceError.set('Units produced must be greater than 0.'); return; }

    this.salePriceLoading.set(true);
    this.salePriceError.set(null);

    this.svc.setSalePrice(this.salePriceRow.woid, Number(this.fSalePrice), Number(this.fUnitsProduced))
      .subscribe({
        next: () => {
          this.salePriceLoading.set(false);
          this.showSalePriceModal.set(false);
          this.salePriceRow = null;
          this.svc.loadProductionCosts();
        },
        error: (err: any) => {
          this.salePriceLoading.set(false);
          this.salePriceError.set(err?.error?.message ?? 'Failed to set sale price.'); // fallback if null
        },
      });
  }

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: ProductionCostRow | null = null;
  deleteLoading = signal(false);

  // Role-based access guards
  get canEdit():  boolean { const r = (this.auth.role() ?? '').toLowerCase(); return r === 'admin' || r === 'finance'; }
  get isAdmin():  boolean { return (this.auth.role() ?? '').toLowerCase() === 'admin'; }

  get availableWOs(): WorkOrderLite[] { return this.svc.pcData()?.workOrders ?? []; } // safe navigation if null

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadProductionCosts();
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow      = null;
    this.fWOID        = '';
    this.fMaterialCost = 0;
    this.fLaborCost    = 0;
    this.fOverheadCost = 0;
    this.fScrapCost    = 0;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(row: ProductionCostRow): void {
    this.modalMode.set('edit');
    this.editRow      = row;
    this.fWOID        = row.woid;
    this.fMaterialCost = row.materialCost;
    this.fLaborCost    = row.laborCost;
    this.fOverheadCost = row.overheadCost;
    this.fScrapCost    = row.scrapCost;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openRecalc(row: ProductionCostRow): void {
    this.modalMode.set('recalc');
    this.editRow      = row;
    this.fWOID        = row.woid;
    this.fMaterialCost = row.materialCost;
    this.fLaborCost    = row.laborCost;
    this.fOverheadCost = row.overheadCost;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // Live total displayed in the modal so the user sees the sum before saving
  get computedTotal(): number {
    return Number(this.fMaterialCost || 0) + Number(this.fLaborCost || 0)
         + Number(this.fOverheadCost || 0) + Number(this.fScrapCost || 0);
  }

  onSubmit(): void {
    this.modalError.set(null);
    const mode = this.modalMode();

    if (mode !== 'recalc' && !this.fWOID) {
      this.modalError.set('Please select a work order.'); return;
    }
    if ([this.fMaterialCost, this.fLaborCost, this.fOverheadCost, this.fScrapCost].some(v => Number(v) < 0)) {
      this.modalError.set('Cost components cannot be negative.'); return;
    }

    this.modalLoading.set(true);
    let obs;
    if (mode === 'create') {
      const payload: ProductionCostPayload = {
        woid: this.fWOID,
        materialCost: Number(this.fMaterialCost),
        laborCost:    Number(this.fLaborCost),
        overheadCost: Number(this.fOverheadCost),
        scrapCost:    Number(this.fScrapCost),
      };
      obs = this.svc.createProductionCost(payload);
    } else if (mode === 'edit') {
      const payload: ProductionCostUpdatePayload = {
        materialCost: Number(this.fMaterialCost),
        laborCost:    Number(this.fLaborCost),
        overheadCost: Number(this.fOverheadCost),
        scrapCost:    Number(this.fScrapCost),
      };
      obs = this.svc.updateProductionCost(this.editRow!.costID, payload);
    } else {
      // Recalc: server re-totals using provided components + auto-summed scrap records
      const payload: RecalculatePayload = {
        materialCost: Number(this.fMaterialCost),
        laborCost:    Number(this.fLaborCost),
        overheadCost: Number(this.fOverheadCost),
      };
      obs = this.svc.recalculateProductionCost(this.fWOID, payload);
    }

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadProductionCosts();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? err?.error?.Message ?? 'Failed to save production cost.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: ProductionCostRow): void {
    this.deletingRow = row;
    this.showDeleteConfirm.set(true);
  }
  cancelDelete(): void {
    this.deletingRow = null;
    this.showDeleteConfirm.set(false);
  }
  doDelete(): void {
    if (!this.deletingRow) return;
    this.deleteLoading.set(true);
    this.svc.deleteProductionCost(this.deletingRow.costID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadProductionCosts();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  // ── Export ────────────────────────────────────────────────────────────────
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['Cost ID', 'WO ID', 'Product', 'Material', 'Labor', 'Overhead', 'Scrap', 'Total', 'Calculated'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [r.costIDShort, r.woidShort, `"${r.woProductTitle}"`,
        r.materialCost, r.laborCost, r.overheadCost, r.scrapCost, r.totalCost, r.calculatedAt].join(',')),
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `production-costs-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('csf-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }

  // ── Modal title helpers ───────────────────────────────────────────────────
  modalTitle(): string {
    const m = this.modalMode();
    if (m === 'create') return 'New Production Cost';
    if (m === 'edit')   return 'Edit Production Cost';
    return 'Recalculate Production Cost';
  }
  modalSub(): string {
    const m = this.modalMode();
    if (m === 'create') return 'Record material, labor and overhead for a work order.';
    if (m === 'edit')   return 'Update the recorded cost components.';
    return 'Creates a new cost snapshot; scrap cost is auto-summed from scrap records.';
  }

  workOrderLabel(w: WorkOrderLite): string {
    return `WO-${w.woid.replace(/-/g,'').slice(-6).toUpperCase()} · ${w.productTitle ?? '—'} · ${w.status}`; // safe navigation if null
  }

  fmt(v: number): string { return this.svc.fmtMoney(v); }
}
