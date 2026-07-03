import {
  Component, inject, signal, computed, OnInit
} from '@angular/core';
import { Router }           from '@angular/router';
import { MrpRunsService, MrpRunRow } from './mrp-runs.service';
import { Pill }             from '../../../shared/components/pill/pill';
import { MrpModal }         from '../mrp-modal/mrp-modal';
import {
  IconPlayerPlay, IconRefresh, IconListCheck,
  IconCheck, IconX, IconClock, IconAlertTriangle,
  IconChevronDown, IconChevronRight, IconPackage,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

// MRP Run = a single execution of Material Requirements Planning that produces planned orders
type FilterTab = 'All' | 'Completed' | 'Failed' | 'Pending';

@Component({
  selector:    'app-mrp-runs-page',
  standalone:  true,
  imports:     [TablerIconComponent, Pill, MrpModal, TranslocoModule],
  templateUrl: './mrp-runs-page.html',
  styleUrl:    './mrp-runs-page.scss',
})
export class MrpRunsPage implements OnInit {

  readonly runs   = inject(MrpRunsService); // inject provides MRP run data and load method
  readonly router = inject(Router);         // inject provides navigation to planned orders page

  // Icons
  readonly iconPlay      = IconPlayerPlay;
  readonly iconRefresh   = IconRefresh;
  readonly iconOrders    = IconListCheck;
  readonly iconCheck     = IconCheck;
  readonly iconX         = IconX;
  readonly iconClock     = IconClock;
  readonly iconWarning   = IconAlertTriangle;
  readonly iconChevDown  = IconChevronDown;
  readonly iconChevRight = IconChevronRight;
  readonly iconPackage   = IconPackage;

  // ── Filter ────────────────────────────────────────────────────
  activeFilter = signal<FilterTab>('All'); // currently selected status tab

  filteredRows = computed(() => {
    const rows   = (this.runs.data() as any)?.rows as MrpRunRow[] ?? [];
    const filter = this.activeFilter();
    return filter === 'All' ? rows : rows.filter((r: MrpRunRow) => r.status === filter);
  });

  // ── Typed data accessors — avoids 'as any' in template ──────
  get pageData() { return (this.runs as any).data() as any; }
  get isLoading(): boolean { return !!(this.runs as any).loading(); } // !! converts to boolean
  get pageError(): string | null { return (this.runs as any).error() as string | null; }
  get totalCount(): number  { return this.pageData?.totalCount     ?? 0; }
  get completedCount(): number { return this.pageData?.completedCount ?? 0; }
  get failedCount(): number { return this.pageData?.failedCount    ?? 0; }
  get lastRun(): any        { return this.pageData?.lastRun        ?? null; }

  // ── Modal ────────────────────────────────────────────────────
  showMrpModal = signal(false);

  // ── Expanded rows ─────────────────────────────────────────────
  expandedIds = new Set<string>();

  ngOnInit(): void {
    (this.runs as any).loadPage();
  }

  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
  }

  toggleRow(runID: string): void {
    if (this.expandedIds.has(runID)) {
      this.expandedIds.delete(runID);
    } else {
      this.expandedIds.add(runID);
    }
  }

  isExpanded(runID: string): boolean {
    return this.expandedIds.has(runID);
  }

  // Navigate to Planned Orders filtered by this run
  viewOrders(runID: string): void {
    this.router.navigate(['/planned-orders'], { queryParams: { runID } });
  }

  onRunMrp(): void {
    this.showMrpModal.set(true);
  }

  onMrpSuccess(): void {
    this.showMrpModal.set(false);
    (this.runs as any).loadPage();
  }

  onRefresh(): void {
    (this.runs as any).loadPage();
  }

  // Status pill variant
  statusVariant(status: MrpRunRow['status']): 'success' | 'danger' | 'warning' | 'info' {
    if (status === 'Completed') return 'success';
    if (status === 'Failed')    return 'danger';
    if (status === 'Running')   return 'info';
    return 'warning';
  }
}
