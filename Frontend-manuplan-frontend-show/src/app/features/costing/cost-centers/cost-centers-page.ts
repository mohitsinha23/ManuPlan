import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  CostingService, CostCenterRow, CostCenterPayload,
  CostCenterType, EntityStatus,
} from '../costing.service';
import { Pill, PillVariant } from '../../../shared/components/pill/pill';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconRefresh, IconX, IconCheck, IconAlertCircle,
  IconBuildingBank,
} from '@tabler/icons-angular';

type FilterTab = 'All' | 'Active' | 'Inactive' | 'Archived';
type ModalMode = 'create' | 'edit';

@Component({
  selector:    'app-cost-centers-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Pill, TranslocoModule],
  templateUrl: './cost-centers-page.html',
  styleUrl:    './cost-centers-page.scss',
})
export class CostCentersPage implements OnInit {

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
  readonly iconCC       = IconBuildingBank;

  readonly typeOptions: CostCenterType[]  = ['Production', 'Service', 'Support', 'Administrative', 'Auxiliary'];
  readonly statusOptions: EntityStatus[]  = ['Active', 'Inactive', 'Archived'];

  // ── Filter & search signals ───────────────────────────────────────────────
  activeFilter = signal<FilterTab>('All');
  searchQuery  = signal('');

  // Re-filters whenever activeFilter or searchQuery changes — no manual refresh needed
  filteredRows = computed(() => {
    const rows   = this.svc.ccData()?.rows ?? [];  // safe navigation if null
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();
    return rows
      .filter(r => filter === 'All' || r.status === filter)
      .filter(r => !q
        || r.name.toLowerCase().includes(q)
        || r.glAccount.toLowerCase().includes(q)
        || r.type.toLowerCase().includes(q)
        || r.costCenterIDShort.toLowerCase().includes(q));
  });

  // ── Modal state signals ───────────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);
  editRow: CostCenterRow | null = null;

  // Form fields prefixed with 'f' to distinguish from display signals
  fName: string             = '';
  fType: CostCenterType     = 'Production';
  fGLAccount: string        = '';   // GL Account = General Ledger account code
  fStatus: EntityStatus     = 'Active';

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: CostCenterRow | null = null;
  deleteLoading     = signal(false);

  // GL Account = General Ledger account code tied to this cost center
  get canEdit():   boolean { const r = (this.auth.role() ?? '').toLowerCase(); return r === 'admin' || r === 'finance'; }
  get isAdmin():   boolean { return (this.auth.role() ?? '').toLowerCase() === 'admin'; }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadCostCenters();
  }

  // ── Filter helpers ────────────────────────────────────────────────────────
  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
    this.searchQuery.set('');
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow      = null;
    this.fName        = '';
    this.fType        = 'Production';
    this.fGLAccount   = '';
    this.fStatus      = 'Active';
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(row: CostCenterRow): void {
    this.modalMode.set('edit');
    this.editRow      = row;
    this.fName        = row.name;
    this.fType        = row.type;
    this.fGLAccount   = row.glAccount;
    this.fStatus      = row.status;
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
    if (!this.fName.trim())      { this.modalError.set('Name is required.'); return; }
    if (!this.fGLAccount.trim()) { this.modalError.set('GL Account is required.'); return; }
    if (this.fName.length > 150) { this.modalError.set('Name cannot exceed 150 characters.'); return; }
    if (this.fGLAccount.length > 50) { this.modalError.set('GL Account cannot exceed 50 characters.'); return; }

    const payload: CostCenterPayload = {
      name:      this.fName.trim(),
      type:      this.fType,
      glAccount: this.fGLAccount.trim(),
      status:    this.fStatus,
    };

    this.modalLoading.set(true);
    // Single expression selects the correct API call based on modal mode
    const obs = this.modalMode() === 'create'
      ? this.svc.createCostCenter(payload)
      : this.svc.updateCostCenter(this.editRow!.costCenterID, payload);

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadCostCenters();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? err?.error?.Message ?? 'Failed to save cost center.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: CostCenterRow): void {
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
    this.svc.deleteCostCenter(this.deletingRow.costCenterID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadCostCenters();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  statusVariant(s: EntityStatus): PillVariant {
    if (s === 'Active')   return 'success';
    if (s === 'Inactive') return 'warning';
    return 'info';
  }

  // Builds a CSV from the currently filtered rows and triggers a browser download
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['ID', 'Name', 'Type', 'GL Account', 'Status'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [r.costCenterIDShort, `"${r.name}"`, r.type, r.glAccount, r.status].join(',')),
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `cost-centers-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  // Closes modal when user clicks the dark overlay behind it (not the modal itself)
  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('csf-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }
}
