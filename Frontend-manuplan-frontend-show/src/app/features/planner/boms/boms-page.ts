import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  BomsService, BomRow, BomCreatePayload,
  ProductDto,
} from './boms.service';
import { Pill } from '../../../shared/components/pill/pill';
import {
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconRefresh, IconChevronDown, IconChevronRight,
  IconBinaryTree, IconAlertCircle, IconX, IconCheck,
  IconCircleCheck, IconLock, IconArchive,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

type FilterTab = 'All' | 'Active' | 'Inactive' | 'Obsolete';
type ModalMode  = 'create' | 'edit';

// Editable form line — used in modal
interface FormLine {
  componentID:   string;
  qtyPer:        number;
  scrapFactor:   number;
  refDesignator: string;
}

@Component({
  selector:    'app-boms-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Pill, TranslocoModule],
  templateUrl: './boms-page.html',
  styleUrl:    './boms-page.scss',
})
export class BomsPage implements OnInit {

  readonly svc  = inject(BomsService);  // inject provides BOM data signals and CRUD methods
  readonly auth = inject(AuthService);  // inject provides current user role for edit guards

  // Icons
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconRefresh  = IconRefresh;
  readonly iconChevDown = IconChevronDown;
  readonly iconChevRight= IconChevronRight;
  readonly iconBom      = IconBinaryTree;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconActivate = IconCircleCheck;
  readonly iconLock     = IconLock;
  readonly iconObsolete = IconArchive;

  // ── Filter & search ──────────────────────────────────────
  activeFilter = signal<FilterTab>('All'); // currently selected status tab
  searchQuery  = signal('');               // text typed into the search box

  filteredRows = computed(() => {
    const rows   = this.svc.data()?.rows ?? [];
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();

    return rows
      .filter(r => filter === 'All' || r.status === filter)
      .filter(r => !q ||
        r.productTitle.toLowerCase().includes(q) ||
        r.productSKU.toLowerCase().includes(q)  ||
        r.version.toLowerCase().includes(q)     ||
        r.bomIDShort.toLowerCase().includes(q)
      );
  });

  // ── Expanded rows ────────────────────────────────────────
  // Tracks which BOM rows have their component lines expanded
  expandedIds = new Set<string>();

  toggleRow(bomID: string): void {
    this.expandedIds.has(bomID)
      ? this.expandedIds.delete(bomID)
      : this.expandedIds.add(bomID);
  }

  isExpanded(bomID: string): boolean {
    return this.expandedIds.has(bomID);
  }

  // ── Modal state ──────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);

  editRow: BomRow | null = null;

  // Form fields
  fProductID    = '';
  fVersion      = '';
  fEffectiveFrom= '';
  fLines: FormLine[] = [];

  // ── Status transition loading ────────────────────────────
  transitioningIds = signal(new Set<string>());

  // ── Delete confirm ───────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: BomRow | null = null;
  deleteLoading = signal(false);

  // ── Role checks ──────────────────────────────────────────
  get canEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner';
  }

  get isAdmin(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin'; // fallback if null
  }

  // All products for dropdown — all types can be component
  get allProducts(): ProductDto[] {
    return this.svc.data()?.products ?? [];
  }

  // Finished-goods products — for parent product dropdown
  get finishedProducts(): ProductDto[] {
    return this.allProducts.filter(p => {
      const t = (p.productType ?? '').toString().toLowerCase();
      return t === 'finished' || t === '0'  || t === 'component' || t === '1';
    });
  }

  // Component + Raw products — for BOM lines (whitelist to avoid Finished slipping through)
  get componentProducts(): ProductDto[] {
    return this.allProducts.filter(p => {
      const t = (p.productType ?? '').toString().toLowerCase().trim();
      return t === 'component' || t === '1' || t === 'raw' || t === '2' || t === 'rawmaterial' || t === 'raw material';
    });
  }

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
    this.editRow        = null;
    this.fProductID     = '';
    this.fVersion       = 'v1.0';
    this.fEffectiveFrom = new Date().toISOString().slice(0, 10);
    this.fLines         = [this.blankLine()];
    this.modalError.set(null);
    this.showModal.set(true);
  }

  // ── Open edit modal ──────────────────────────────────────
  openEdit(row: BomRow): void {
    this.modalMode.set('edit');
    this.editRow        = row;
    this.fProductID     = row.productID;
    this.fVersion       = row.version;
    this.fEffectiveFrom = row.rawEffective;
    this.fLines         = row.lines.map(l => ({
      componentID:   l.componentID,
      qtyPer:        l.qtyPer,
      scrapFactor:   l.scrapFactor,
      refDesignator: l.refDesignator === '—' ? '' : l.refDesignator,
    }));
    if (this.fLines.length === 0) this.fLines = [this.blankLine()];
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // ── BOM Lines helpers ────────────────────────────────────
  blankLine(): FormLine {
    return { componentID: '', qtyPer: 1, scrapFactor: 0, refDesignator: '' };
  }

  addLine(): void {
    this.fLines = [...this.fLines, this.blankLine()];
  }

  // Prevents removing the last remaining line
  removeLine(idx: number): void {
    if (this.fLines.length <= 1) return;
    this.fLines = this.fLines.filter((_, i) => i !== idx);
  }

  // Immutable update — creates a new array so Angular's change detection picks it up
  updateLine(idx: number, field: keyof FormLine, value: any): void {
    this.fLines = this.fLines.map((l, i) =>
      i === idx ? { ...l, [field]: value } : l
    );
  }

  // ── Submit ───────────────────────────────────────────────
  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fProductID) {
      this.modalError.set('Please select a product.'); return;
    }
    if (!this.fVersion.trim()) {
      this.modalError.set('Version is required.'); return;
    }
    if (!this.fEffectiveFrom) {
      this.modalError.set('Effective from date is required.'); return;
    }
    if (this.fLines.some(l => !l.componentID)) {
      this.modalError.set('All BOM lines must have a component selected.'); return;
    }
    if (this.fLines.some(l => l.qtyPer <= 0)) {
      this.modalError.set('Qty per must be greater than 0 for all lines.'); return;
    }

    const payload: BomCreatePayload = {
      productID:     this.fProductID,
      version:       this.fVersion.trim(),
      effectiveFrom: `${this.fEffectiveFrom}T00:00:00`,
      lines:         this.fLines.map(l => ({
        componentID:         l.componentID,
        qtyPer:              Number(l.qtyPer),
        scrapFactor:         Number(l.scrapFactor),
        referenceDesignator: l.refDesignator.trim() || null,
      })),
    };

    this.modalLoading.set(true);

    // Reuse the same submit handler for create and edit
    const obs = this.modalMode() === 'create'
      ? this.svc.create(payload)
      : this.svc.update(this.editRow!.bomID, payload);

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadPage();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(
          err?.error?.Message ?? err?.error?.message ?? 'Failed to save BOM.'
        );
      },
    });
  }

  // ── Status transitions ───────────────────────────────────
  // BOM lifecycle: Inactive (0) → Active (1) → Obsolete (2)
  activate(row: BomRow): void  { this.transition(row, 0); }
  deactivate(row: BomRow): void { this.transition(row, 1); }
  obsolete(row: BomRow): void  { this.transition(row, 2); }

  private transition(row: BomRow, newStatus: 0 | 1 | 2): void {
    const ids = new Set(this.transitioningIds());
    ids.add(row.bomID);
    this.transitioningIds.set(ids);

    this.svc.updateStatus(row.bomID, { status: newStatus }).subscribe({
      next: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.bomID);
        this.transitioningIds.set(done);
        this.svc.loadPage();
      },
      error: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.bomID);
        this.transitioningIds.set(done);
      },
    });
  }

  isTransitioning(bomID: string): boolean {
    return this.transitioningIds().has(bomID);
  }

  // ── Delete ───────────────────────────────────────────────
  confirmDelete(row: BomRow): void {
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
    this.svc.delete(this.deletingRow.bomID).subscribe({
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
    const headers = ['BOM ID', 'Product', 'SKU', 'Version', 'Lines', 'Effective From', 'Status'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        r.bomIDShort, `"${r.productTitle}"`, r.productSKU,
        r.version, r.lineCount, r.effectiveFrom, r.status
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `boms-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('bom-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }

  // Status pill variant
  statusVariant(s: BomRow['status']): 'success' | 'warning' | 'danger' {
    if (s === 'Active')   return 'success';
    if (s === 'Inactive') return 'warning';
    return 'danger';
  }
}
