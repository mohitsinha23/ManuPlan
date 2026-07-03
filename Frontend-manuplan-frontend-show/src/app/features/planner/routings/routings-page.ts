import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  RoutingsService, RoutingRow, RoutingCreatePayload,
  ProductDto, WorkCenterDto,
} from './routings.service';
import { Pill } from '../../../shared/components/pill/pill';
import {
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconRefresh, IconChevronDown, IconChevronRight,
  IconRoute, IconAlertCircle, IconX, IconCheck,
  IconCircleCheck, IconLock, IconArchive,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

type FilterTab = 'All' | 'Active' | 'Inactive' | 'Obsolete';
type ModalMode  = 'create' | 'edit';

// A single operation step in the routing form — opSeq is the ordering key
interface FormOp {
  opSeq:        number;
  workCenterID: string;
  stdTime:      number;
  setupTime:    number;
}

@Component({
  selector:    'app-routings-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Pill, TranslocoModule],
  templateUrl: './routings-page.html',
  styleUrl:    './routings-page.scss',
})
export class RoutingsPage implements OnInit {

  readonly svc  = inject(RoutingsService); // inject provides routing data signals and CRUD methods
  readonly auth = inject(AuthService);     // inject provides current user role for edit guards

  // Icons
  readonly iconPlus      = IconPlus;
  readonly iconDownload  = IconDownload;
  readonly iconEdit      = IconEdit;
  readonly iconTrash     = IconTrash;
  readonly iconRefresh   = IconRefresh;
  readonly iconChevDown  = IconChevronDown;
  readonly iconChevRight = IconChevronRight;
  readonly iconRoute     = IconRoute;
  readonly iconAlert     = IconAlertCircle;
  readonly iconX         = IconX;
  readonly iconCheck     = IconCheck;
  readonly iconActivate  = IconCircleCheck;
  readonly iconLock      = IconLock;
  readonly iconObsolete  = IconArchive;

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
        r.productSKU.toLowerCase().includes(q)   ||
        r.version.toLowerCase().includes(q)      ||
        r.routingIDShort.toLowerCase().includes(q)
      );
  });

  // ── Expanded rows ────────────────────────────────────────
  expandedIds = new Set<string>();

  toggleRow(id: string): void {
    this.expandedIds.has(id) ? this.expandedIds.delete(id) : this.expandedIds.add(id);
  }
  isExpanded(id: string): boolean { return this.expandedIds.has(id); }

  // ── Modal ────────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);

  editRow: RoutingRow | null = null;

  fProductID = '';
  fVersion   = '';
  fOps: FormOp[] = [];

  // ── Status transition ────────────────────────────────────
  transitioningIds = signal(new Set<string>());

  // ── Delete ───────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: RoutingRow | null = null;
  deleteLoading = signal(false);

  // ── Role checks ──────────────────────────────────────────
  get canEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner';
  }
  get isAdmin(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin'; // fallback if null
  }

  // Only finished/component products can have a routing
  get finishedProducts(): ProductDto[] {
    return (this.svc.data()?.products ?? []).filter(p => {
      const t = (p.productType ?? '').toString().toLowerCase();
      return t === 'finished' || t === '0' || t === 'component' || t === '1';
    });
  }

  get workCenters(): WorkCenterDto[] {
    return this.svc.data()?.workCenters ?? [];
  }

  // Total std time for current form ops — shown in modal footer
  get formTotalTime(): string {
    const total = this.fOps.reduce((s, o) => s + (Number(o.stdTime) || 0), 0); // sum all op stdTimes
    return this.svc.fmtTime(total); // formats as "2h 30m"
  }

  ngOnInit(): void { this.svc.loadPage(); }

  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
    this.searchQuery.set('');
  }

  // ── Open create ──────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow   = null;
    this.fProductID = '';
    this.fVersion   = 'v1.0';
    this.fOps       = [this.blankOp(1)];
    this.modalError.set(null);
    this.showModal.set(true);
  }

  // ── Open edit ────────────────────────────────────────────
  openEdit(row: RoutingRow): void {
    this.modalMode.set('edit');
    this.editRow    = row;
    this.fProductID = row.productID;
    this.fVersion   = row.version;
    this.fOps       = row.operations.map(op => ({
      opSeq:        op.opSeq,
      workCenterID: op.workCenterID,
      stdTime:      op.stdTime,
      setupTime:    op.setupTime,
    }));
    if (this.fOps.length === 0) this.fOps = [this.blankOp(1)];
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // ── Ops helpers ──────────────────────────────────────────
  blankOp(seq: number): FormOp {
    return { opSeq: seq, workCenterID: '', stdTime: 1, setupTime: 0 };
  }

  // New ops get a sequence number that is max+10 to leave room for reordering
  addOp(): void {
    const nextSeq = this.fOps.length > 0
      ? Math.max(...this.fOps.map(o => o.opSeq)) + 10
      : 10;
    this.fOps = [...this.fOps, this.blankOp(nextSeq)];
  }

  // Prevents removing the last remaining operation
  removeOp(idx: number): void {
    if (this.fOps.length <= 1) return;
    this.fOps = this.fOps.filter((_, i) => i !== idx);
  }

  // Immutable update — creates a new array for change detection
  updateOp(idx: number, field: keyof FormOp, value: any): void {
    this.fOps = this.fOps.map((op, i) =>
      i === idx ? { ...op, [field]: value } : op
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
    if (this.fOps.some(o => !o.workCenterID)) {
      this.modalError.set('All operations must have a work center selected.'); return;
    }
    if (this.fOps.some(o => Number(o.stdTime) <= 0)) {
      this.modalError.set('Standard time must be greater than 0 for all operations.'); return;
    }

    // Re-number opSeq sequentially: 10, 20, 30...
    const payload: RoutingCreatePayload = {
      productID:  this.fProductID,
      version:    this.fVersion.trim(),
      operations: this.fOps.map((op, i) => ({
        opSeq:        i + 1,
        workCenterID: op.workCenterID,
        stdTime:      Number(op.stdTime),
        setupTime:    Number(op.setupTime) || 0,
      })),
    };

    this.modalLoading.set(true);

    const obs = this.modalMode() === 'create'
      ? this.svc.create(payload)
      : this.svc.update(this.editRow!.routingID, payload);

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadPage();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(
          err?.error?.Message ?? err?.error?.message ?? 'Failed to save routing.'
        );
      },
    });
  }

  // ── Status transitions ───────────────────────────────────
  // Routing lifecycle: Active (0) → Inactive (1) → Obsolete (2)
  activate(row: RoutingRow): void   { this.transition(row, 0); }
  deactivate(row: RoutingRow): void { this.transition(row, 1); }
  obsolete(row: RoutingRow): void   { this.transition(row, 2); }

  private transition(row: RoutingRow, newStatus: 0 | 1 | 2): void {
    const ids = new Set(this.transitioningIds());
    ids.add(row.routingID);
    this.transitioningIds.set(ids);

    this.svc.updateStatus(row.routingID, { status: newStatus }).subscribe({
      next: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.routingID);
        this.transitioningIds.set(done);
        this.svc.loadPage();
      },
      error: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.routingID);
        this.transitioningIds.set(done);
      },
    });
  }

  isTransitioning(id: string): boolean {
    return this.transitioningIds().has(id);
  }

  // ── Delete ───────────────────────────────────────────────
  confirmDelete(row: RoutingRow): void {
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
    this.svc.delete(this.deletingRow.routingID).subscribe({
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
    const headers = ['Routing ID', 'Product', 'SKU', 'Version', 'Ops', 'Total Std Time', 'Status'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        r.routingIDShort, `"${r.productTitle}"`, r.productSKU,
        r.version, r.opCount, r.totalTimeLabel, r.status
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `routings-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('rt-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }

  statusVariant(s: RoutingRow['status']): 'success' | 'warning' | 'danger' {
    if (s === 'Active')   return 'success';
    if (s === 'Inactive') return 'warning';
    return 'danger';
  }
}
