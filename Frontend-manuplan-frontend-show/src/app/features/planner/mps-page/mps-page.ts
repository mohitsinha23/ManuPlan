import {
  Component, inject, signal, computed, OnInit, HostListener
} from '@angular/core';
import { FormsModule }  from '@angular/forms';
import { AuthService }  from '../../../core/auth/auth.service';
import { MpsService, MpsRow, MpsCreatePayload, MpsUpdatePayload } from '../mps.service';
import { Card }         from '../../../shared/components/card/card';
import { Pill }         from '../../../shared/components/pill/pill';
import {
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconCircleCheck, IconLock, IconX, IconCalendar,
  IconPackage, IconInfoCircle, IconRefresh, IconDotsVertical,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

type FilterTab  = 'All' | 'Active' | 'Draft' | 'Closed';
type ModalMode  = 'create' | 'edit';

@Component({
  selector:    'app-mps-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Card, Pill, TranslocoModule],
  templateUrl: './mps-page.html',
  styleUrl:    './mps-page.scss',
})
export class MpsPage implements OnInit {

  readonly mps  = inject(MpsService);  // inject provides MPS data signals and CRUD methods
  readonly auth = inject(AuthService); // inject provides current user role for admin guards

  // Icons
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconCheck    = IconCircleCheck;
  readonly iconLock     = IconLock;
  readonly iconX        = IconX;
  readonly iconCal      = IconCalendar;
  readonly iconPackage  = IconPackage;
  readonly iconInfo     = IconInfoCircle;
  readonly iconRefresh  = IconRefresh;
  readonly iconDots     = IconDotsVertical;

  // ── Filter & search ───────────────────────────────────────────
  activeFilter = signal<FilterTab>('All'); // currently selected status tab
  searchQuery  = signal('');               // text typed into the search box

  // Derived from service data — recomputes whenever filter or search changes
  filteredRows = computed(() => {
    const rows   = (this.mps.data() as any)?.rows as MpsRow[] ?? [];
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();

    return rows
      .filter((r: MpsRow) => filter === 'All' || r.status === filter)
      .filter((r: MpsRow) => !q || r.product.toLowerCase().includes(q) || r.mpsidShort.toLowerCase().includes(q));
  });

  // ── Modal state ───────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);

  // Holds the row being edited — null when creating
  editRow: MpsRow | null = null;

  // Form fields
  fProductID   = '';
  fPeriodStart = '';
  fPeriodEnd   = '';
  fWeek1       = 0;
  fWeek2       = 0;
  fWeek3       = 0;
  fWeek4       = 0;

  // Live total shown next to weekly inputs — recalculates on each keystroke
  get fTotal(): number { return this.fWeek1 + this.fWeek2 + this.fWeek3 + this.fWeek4; }

  // ── Delete confirm ────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: MpsRow | null = null;
  deleteLoading = signal(false);

  // ── Status transition loading ─────────────────────────────────
  // Tracks which mpsids have an in-flight status change (Activate / Close)
  transitioningIds = signal(new Set<string>());

  // ── Admin check ───────────────────────────────────────────────
  get isAdmin(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin'; // fallback if null
  }

  ngOnInit(): void {
    (this.mps as any).loadPage();
  }

  // ── Filter tabs ───────────────────────────────────────────────
  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
    this.searchQuery.set('');
  }

  // ── Open create modal ─────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow      = null;
    this.fProductID   = '';
    this.fPeriodStart = this.today();
    this.fPeriodEnd   = '';
    this.fWeek1 = this.fWeek2 = this.fWeek3 = this.fWeek4 = 0;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  // ── Open edit modal ───────────────────────────────────────────
  openEdit(row: MpsRow): void {
    this.modalMode.set('edit');
    this.editRow      = row;
    this.fProductID   = row.productID;
    this.fPeriodStart = row.rawPeriodStart;
    this.fPeriodEnd   = row.rawPeriodEnd;
    this.fWeek1       = row.demand.week1;
    this.fWeek2       = row.demand.week2;
    this.fWeek3       = row.demand.week3;
    this.fWeek4       = row.demand.week4;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // ── Submit create / edit ──────────────────────────────────────
  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fProductID && this.modalMode() === 'create') {
      this.modalError.set('Please select a product.'); return;
    }
    if (!this.fPeriodStart) {
      this.modalError.set('Please select a period start date.'); return;
    }
    if (!this.fPeriodEnd) {
      this.modalError.set('Please select a period end date.'); return;
    }
    if (new Date(this.fPeriodEnd) <= new Date(this.fPeriodStart)) {
      this.modalError.set('Period end must be after period start.'); return;
    }
    if (this.fTotal <= 0) {
      this.modalError.set('Total demand must be greater than 0.'); return;
    }

    const mps = this.mps as any;
    const demandPlanJSON = mps.buildDemandJson(this.fWeek1, this.fWeek2, this.fWeek3, this.fWeek4);
    this.modalLoading.set(true);

    if (this.modalMode() === 'create') {
      const payload: MpsCreatePayload = {
        productID:      this.fProductID,
        // Append T00:00:00 so backend receives a full ISO datetime
        periodStart:    `${this.fPeriodStart}T00:00:00`,
        periodEnd:      `${this.fPeriodEnd}T00:00:00`,
        demandPlanJSON,
      };
      mps.create(payload).subscribe({
        next: () => { 
          this.modalLoading.set(false); 
          this.showModal.set(false); 
          mps.loadPage(); 
        },
        error: (err: any) => { 
          this.modalLoading.set(false); 
          this.modalError.set(err?.error?.message ?? 'Failed to create MPS line.'); 
        },
      });
    } else {
      const payload: MpsUpdatePayload = {
        periodStart:    `${this.fPeriodStart}T00:00:00`,
        periodEnd:      `${this.fPeriodEnd}T00:00:00`,
        demandPlanJSON,
        status:         this.editRow!.statusNum,
      };
      mps.update(this.editRow!.mpsid, payload).subscribe({
        next: () => { this.modalLoading.set(false); this.showModal.set(false); mps.loadPage(); },
        error: (err: any) => { this.modalLoading.set(false); this.modalError.set(err?.error?.message ?? 'Failed to update MPS line.'); },
      });
    }
  }

  // ── Kebab menu ────────────────────────────────────────────────
  readonly openMenuId  = signal<string | null>(null);
  readonly menuTop     = signal(0);
  readonly menuRight   = signal(0);
  readonly menuFlipUp  = signal(false);

  private readonly DROPDOWN_HEIGHT = 120;

  // Positions the dropdown near the trigger button, flipping up if near viewport bottom
  toggleMenu(mpsid: string, e: MouseEvent): void {
    e.stopPropagation();
    const opening = this.openMenuId() !== mpsid;
    this.openMenuId.set(opening ? mpsid : null);
    if (opening) {
      const rect = (e.currentTarget as HTMLElement).getBoundingClientRect();
      const flipUp = rect.bottom + this.DROPDOWN_HEIGHT > window.innerHeight;
      this.menuFlipUp.set(flipUp);
      this.menuTop.set(flipUp ? rect.top - 5 : rect.bottom + 5);
      this.menuRight.set(window.innerWidth - rect.right);
    }
  }

  // Close any open dropdown when the user clicks elsewhere on the page
  @HostListener('document:click')
  onDocClick(): void { this.openMenuId.set(null); }

  // ── Close confirmation ────────────────────────────────────────
  readonly confirmingCloseRow = signal<MpsRow | null>(null);

  requestClose(row: MpsRow): void  { this.confirmingCloseRow.set(row); }
  cancelClose(): void               { this.confirmingCloseRow.set(null); }
  isConfirmingClose(mpsid: string): boolean { return this.confirmingCloseRow()?.mpsid === mpsid; }

  // ── Status transitions ────────────────────────────────────────
  activate(row: MpsRow): void { this.transition(row, 1); }
  close(row: MpsRow): void {
    this.confirmingCloseRow.set(null);
    this.transition(row, 2);
  }

  // Shared status-change logic — adds row to transitioningIds for spinner, then reloads
  private transition(row: MpsRow, newStatus: 0 | 1 | 2): void {
    const ids = new Set(this.transitioningIds());
    ids.add(row.mpsid);
    this.transitioningIds.set(ids);

    const mps = this.mps as any;
    const payload: MpsUpdatePayload = {
      periodStart:    `${row.rawPeriodStart}T00:00:00`,
      periodEnd:      `${row.rawPeriodEnd}T00:00:00`,
      demandPlanJSON: mps.buildDemandJson(row.demand.week1, row.demand.week2, row.demand.week3, row.demand.week4),
      status:         newStatus,
    };

    mps.update(row.mpsid, payload).subscribe({
      next: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.mpsid);
        this.transitioningIds.set(done);
        mps.loadPage();
      },
      error: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.mpsid);
        this.transitioningIds.set(done);
      },
    });
  }

  isTransitioning(mpsid: string): boolean {
    return this.transitioningIds().has(mpsid);
  }

  // ── Delete ────────────────────────────────────────────────────
  confirmDelete(row: MpsRow): void {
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
    const mps = this.mps as any;
    mps.delete(this.deletingRow.mpsid).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        mps.loadPage();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  // ── Export CSV ────────────────────────────────────────────────
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['MPS ID', 'Product', 'Period', 'W1', 'W2', 'W3', 'W4', 'Total', 'Status'];
    const csv = [
      headers.join(','),
      ...rows.map((r: MpsRow) => [
        r.mpsidShort, r.product, r.periodRange,
        r.demand.week1, r.demand.week2, r.demand.week3, r.demand.week4,
        r.demand.total, r.status
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = `mps-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  // ── Sparkline bar height ──────────────────────────────────────
  // Normalises a weekly value to a pixel height relative to the max week
  sparkHeight(val: number, demand: MpsRow['demand']): number {
    const max = Math.max(demand.week1, demand.week2, demand.week3, demand.week4, 1);
    return Math.max(4, Math.round((val / max) * 28));
  }

  private today(): string {
    return new Date().toISOString().slice(0, 10);
  }

  // Close modal when user clicks outside the panel (on the overlay backdrop)
  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('mps-overlay')) {
      sig.set(false);
    }
  }
}
