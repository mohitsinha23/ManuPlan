import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { ProductsService, ProductRow, ProductCreatePayload, ProductUpdatePayload } from './products.service';
import { Pill } from '../../../shared/components/pill/pill';
import {
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconRefresh, IconSearch, IconPackage,
  IconAlertCircle, IconX, IconCheck,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

// Products are categorised as Finished Good, Component, or Raw Material
type FilterTab = 'Finished' | 'Component' | 'Raw';
type ModalMode  = 'create' | 'edit';

@Component({
  selector:    'app-products-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Pill, TranslocoModule],
  templateUrl: './products-page.html',
  styleUrl:    './products-page.scss',
})
export class ProductsPage implements OnInit {

  readonly svc  = inject(ProductsService); // inject provides product data signals and CRUD methods
  readonly auth = inject(AuthService);     // inject provides current user role for edit guards

  // Icons
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconRefresh  = IconRefresh;
  readonly iconSearch   = IconSearch;
  readonly iconPackage  = IconPackage;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;

  // ── Filter & search ──────────────────────────────────────
  activeFilter = signal<FilterTab>('Finished'); // currently selected type tab
  searchQuery  = signal('');                    // text typed into the search box

  // Derived list — recomputes whenever filter, search, or data changes
  filteredRows = computed(() => {
    const rows   = this.svc.data()?.rows ?? [];
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();

    return rows
      .filter(r => r.type === filter)
      .filter(r => !q ||
        r.title.toLowerCase().includes(q) ||
        r.sku.toLowerCase().includes(q) ||
        r.idShort.toLowerCase().includes(q)
      );
  });

  // ── Modal state ──────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);

  editRow: ProductRow | null = null;

  // Form fields
  fSku    = '';
  fTitle  = '';
  fDesc   = '';
  fUom    = 'pcs';
  fType   = 0;   // 0=Finished, 1=Component, 2=Raw

  // ── Delete confirm ───────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: ProductRow | null = null;
  deleteLoading = signal(false);

  // ── Role check ───────────────────────────────────────────
  get canEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner';
  }

  get isAdmin(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin'; // fallback if null
  }

  readonly typeOptions = [
    { label: 'Finished Good', value: 0 },
    { label: 'Component',     value: 1 },
    { label: 'Raw Material',  value: 2 },
  ];

  readonly uomOptions = ['pcs', 'kg', 'g', 'm', 'cm', 'mm', 'L', 'mL', 'box', 'set', 'roll', 'sheet'];

  ngOnInit(): void {
    this.svc.loadPage();
  }

  // ── Filter ───────────────────────────────────────────────
  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
    this.searchQuery.set('');
  }

  // ── Open create modal ────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow = null;
    this.fSku    = '';
    this.fTitle  = '';
    this.fDesc   = '';
    this.fUom    = 'pcs';
    this.fType   = 0;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  // ── Open edit modal ──────────────────────────────────────
  openEdit(row: ProductRow): void {
    this.modalMode.set('edit');
    this.editRow = row;
    this.fSku    = row.sku;
    this.fTitle  = row.title;
    this.fDesc   = row.description;
    this.fUom    = row.uom;
    // Map display type back to numeric enum for the API payload (0=Finished, 1=Component, 2=Raw)
    this.fType   = row.type === 'Finished' ? 0 : row.type === 'Component' ? 1 : 2;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // ── Submit create / edit ─────────────────────────────────
  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fSku.trim()) {
      this.modalError.set('SKU is required.'); return;
    }
    if (!this.fTitle.trim()) {
      this.modalError.set('Title is required.'); return;
    }
    if (this.fTitle.trim().length < 3) {
      this.modalError.set('Title must be at least 3 characters.'); return;
    }
    if (!this.fUom.trim()) {
      this.modalError.set('Unit of measure is required.'); return;
    }

    const payload: ProductCreatePayload = {
      sku:           this.fSku.trim(),
      title:         this.fTitle.trim(),
      description:   this.fDesc.trim(),
      unitOfMeasure: this.fUom.trim(),
      productType:   Number(this.fType),
    };

    this.modalLoading.set(true);

    if (this.modalMode() === 'create') {
      this.svc.create(payload).subscribe({
        next: () => {
          this.modalLoading.set(false);
          this.showModal.set(false);
          this.svc.loadPage();
        },
        error: (err: any) => {
          this.modalLoading.set(false);
          this.modalError.set(
            err?.error?.Message ?? err?.error?.message ?? 'Failed to create product.'
          );
        },
      });
    } else {
      this.svc.update(this.editRow!.productID, payload).subscribe({
        next: () => {
          this.modalLoading.set(false);
          this.showModal.set(false);
          this.svc.loadPage();
        },
        error: (err: any) => {
          this.modalLoading.set(false);
          this.modalError.set(
            err?.error?.Message ?? err?.error?.message ?? 'Failed to update product.'
          );
        },
      });
    }
  }

  // ── Delete ───────────────────────────────────────────────
  confirmDelete(row: ProductRow): void {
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
    this.svc.delete(this.deletingRow.productID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadPage();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  // ── Export CSV ───────────────────────────────────────────
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['Product ID', 'SKU', 'Title', 'Type', 'UOM', 'Status', 'Created'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        r.idShort, r.sku, `"${r.title}"`, r.type, r.uom, r.status, r.createdAt
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `products-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  // ── Backdrop click ───────────────────────────────────────
  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('prd-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }
}
