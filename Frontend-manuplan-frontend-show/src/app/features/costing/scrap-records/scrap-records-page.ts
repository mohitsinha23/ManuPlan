import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  CostingService, ScrapRecordRow, ScrapRecordCreatePayload, ScrapRecordUpdatePayload,
  WorkOrderLite, ProductLite,
} from '../costing.service';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconEdit, IconTrash, IconRefresh,
  IconX, IconCheck, IconAlertCircle, IconChartBar,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

type ModalMode = 'create' | 'edit';

@Component({
  selector:    'app-scrap-records-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, TranslocoModule],
  templateUrl: './scrap-records-page.html',
  styleUrl:    './scrap-records-page.scss',
})
export class ScrapRecordsPage implements OnInit {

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
  readonly iconScrap    = IconChartBar;

  // ── Search & filter signals ───────────────────────────────────────────────
  searchQuery = signal('');

  filteredRows = computed(() => {
    const rows = this.svc.srData()?.rows ?? [];  // safe navigation if null
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return rows;
    return rows.filter(r =>
      r.scrapIDShort.toLowerCase().includes(q)
      || r.woidShort.toLowerCase().includes(q)
      || r.productTitle.toLowerCase().includes(q)
      || r.productSKU.toLowerCase().includes(q)
      || r.reason.toLowerCase().includes(q));
  });

  // ── Modal state signals ───────────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);
  editRow: ScrapRecordRow | null = null;

  // Form fields prefixed 'f' to distinguish from display signals
  fWOID:       string = '';
  fProductID:  string = '';
  fQty:        number = 1;
  fReason:     string = '';
  fCostImpact: number = 0;

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: ScrapRecordRow | null = null;
  deleteLoading = signal(false);

  // Backend: Create -> Admin/Finance/Supervisor/Operator; Update -> Admin/Finance/Supervisor; Delete -> Admin only
  get canCreate(): boolean { const r = (this.auth.role() ?? '').toLowerCase(); return ['admin','finance','supervisor','operator'].includes(r); }
  get canEdit():   boolean { const r = (this.auth.role() ?? '').toLowerCase(); return ['admin','finance','supervisor'].includes(r); }
  get isAdmin():   boolean { return (this.auth.role() ?? '').toLowerCase() === 'admin'; }

  get availableWOs():       WorkOrderLite[] { return this.svc.srData()?.workOrders ?? []; } // safe navigation if null
  get availableProducts():  ProductLite[]   { return this.svc.srData()?.products   ?? []; } // safe navigation if null

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadScrapRecords();
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow     = null;
    this.fWOID       = '';
    this.fProductID  = '';
    this.fQty        = 1;
    this.fReason     = '';
    this.fCostImpact = 0;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(row: ScrapRecordRow): void {
    this.modalMode.set('edit');
    this.editRow     = row;
    this.fWOID       = row.woid;
    this.fProductID  = row.productID;
    this.fQty        = row.qty;
    // '—' is the display placeholder for null reason — convert back to empty string for the form
    this.fReason     = row.reason === '—' ? '' : row.reason;
    this.fCostImpact = row.costImpact;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  onSubmit(): void {
    this.modalError.set(null);
    if (Number(this.fQty) <= 0) {
      this.modalError.set('Quantity must be greater than 0.'); return;
    }
    if (Number(this.fCostImpact) < 0) {
      this.modalError.set('Cost impact cannot be negative.'); return;
    }
    if (this.modalMode() === 'create' && !this.fWOID) {
      this.modalError.set('Please select a work order.'); return;
    }
    if (this.modalMode() === 'create' && !this.fProductID) {
      this.modalError.set('Please select a product.'); return;
    }

    this.modalLoading.set(true);

    let obs;
    if (this.modalMode() === 'create') {
      const userId = this.auth.user()?.userId ?? ''; // safe navigation if null
      const payload: ScrapRecordCreatePayload = {
        woid:         this.fWOID,
        productID:    this.fProductID,
        qty:          Number(this.fQty),
        reason:       this.fReason.trim() || null,
        recordedByFK: userId,
        costImpact:   Number(this.fCostImpact),
      };
      obs = this.svc.createScrapRecord(payload);
    } else {
      const payload: ScrapRecordUpdatePayload = {
        qty:        Number(this.fQty),
        reason:     this.fReason.trim() || null,
        costImpact: Number(this.fCostImpact),
      };
      obs = this.svc.updateScrapRecord(this.editRow!.scrapID, payload);
    }

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadScrapRecords();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? err?.error?.Message ?? 'Failed to save scrap record.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: ScrapRecordRow): void {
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
    this.svc.deleteScrapRecord(this.deletingRow.scrapID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadScrapRecords();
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
    const headers = ['Scrap ID', 'WO', 'Product', 'SKU', 'Qty', 'Reason', 'Cost Impact', 'Recorded'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [r.scrapIDShort, r.woidShort, `"${r.productTitle}"`, r.productSKU,
        r.qty, `"${r.reason}"`, r.costImpact, r.recordedAt].join(',')),
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `scrap-records-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('csf-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }

  workOrderLabel(w: WorkOrderLite): string {
    return `WO-${w.woid.replace(/-/g,'').slice(-6).toUpperCase()} · ${w.productTitle ?? '—'} · ${w.status}`; // safe navigation if null
  }
  productLabel(p: ProductLite): string {
    return `${p.title || '—'} (${p.sku || '—'})`;
  }

  fmt(v: number): string { return this.svc.fmtMoney(v); }
}
