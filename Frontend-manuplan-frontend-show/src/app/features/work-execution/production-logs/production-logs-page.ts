import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  WorkExecutionService, ProductionLogRow, WorkOrderRow, OperationRow,
} from '../../../core/services/work-execution.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TablerIconComponent,
  IconChartLine, IconSearch, IconRefresh, IconAlertTriangle,
  IconPlus, IconX,
} from '@tabler/icons-angular';
import { Card } from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

type DateRange  = 'all' | '24h' | '7d' | '30d';
// EventType mirrors the backend enum — Start/Stop track operation lifecycle; Output logs qty
type EventType  = 'Start' | 'Stop' | 'Output' | 'Quality';

@Component({
  selector: 'app-production-logs-page',
  standalone: true,
  templateUrl: './production-logs-page.html',
  styleUrl: './production-logs-page.scss',
  imports: [CommonModule, FormsModule, TablerIconComponent, Card, TranslocoModule],
})
export class ProductionLogsPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(WorkExecutionService);   // production log + WO + ops API
  private readonly destroyRef = inject(DestroyRef);             // triggers cleanup on destroy
  private readonly toast      = inject(ToastService);           // show success/error toasts
  readonly auth               = inject(AuthService);            // current user + role

  readonly icons = {
    logs:    IconChartLine,
    search:  IconSearch,
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    add:     IconPlus,
    close:   IconX,
  };

  readonly dateRanges: { value: DateRange; label: string }[] = [
    { value: 'all', label: 'All Time' },
    { value: '24h', label: 'Last 24h' },
    { value: '7d',  label: 'Last 7 Days' },
    { value: '30d', label: 'Last 30 Days' },
  ];

  readonly eventTypes: { value: EventType; label: string; hint: string }[] = [
    { value: 'Start',   label: 'Start',   hint: 'Work started on this operation' },
    { value: 'Stop',    label: 'Stop',    hint: 'Work paused or stopped' },
    { value: 'Output',  label: 'Output',  hint: 'Units produced + scrap recorded' },
    { value: 'Quality', label: 'Quality', hint: 'Quality check result recorded' },
  ];

  // ── List state ──────────────────────────────────────────────
  readonly allRows     = signal<ProductionLogRow[]>([]);  // full unfiltered list from API
  readonly isLoading   = signal(true);                    // shows spinner while fetching
  readonly errorMsg    = signal('');                      // displayed if fetch fails
  readonly search      = signal('');                      // text filter bound to search input
  readonly dateRange   = signal<DateRange>('all');        // active date range filter
  readonly currentPage = signal(1);                       // active page number
  readonly pageSize    = signal(25);                      // rows per page

  // ── Dropdown data ────────────────────────────────────────────
  readonly workOrders = signal<WorkOrderRow[]>([]);   // populated in fetch; used in create form
  readonly allOps     = signal<OperationRow[]>([]);   // filtered by WO selection in the form

  // ── Modal state ──────────────────────────────────────────────
  readonly showModal    = signal(false);
  readonly isSubmitting = signal(false);
  readonly modalError   = signal('');

  // ── Form fields ──────────────────────────────────────────────
  readonly formWoid        = signal('');
  readonly formOpId        = signal('');
  readonly formEventType   = signal<EventType>('Output');
  readonly formQtyProduced = signal<number>(1);
  readonly formScrapQty    = signal<number>(0);
  readonly formNotes       = signal('');

  // ── Role checks ──────────────────────────────────────────────
  readonly canLog = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'operator' || r === 'supervisor' || r === 'admin';
  });

  // Ops filtered by selected WO — shown in the operation dropdown
  readonly filteredOps = computed(() =>
    this.allOps().filter(op => op.woid === this.formWoid())
  );

  readonly isOutputEvent = computed(() => this.formEventType() === 'Output');

  // Live yield preview shown in the form as the user fills in passed/scrap quantities
  readonly yieldPreview = computed(() => {
    const total = this.formQtyProduced() + this.formScrapQty();
    return total > 0 ? Math.round((this.formQtyProduced() / total) * 100) : 100;
  });

  // ── Computed list ────────────────────────────────────────────
  readonly filtered = computed<ProductionLogRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const dr = this.dateRange();

    // Calculate the cutoff timestamp for the selected date range
    const cutoff =
      dr === '24h' ? Date.now() - 24 * 3600 * 1000 :
      dr === '7d'  ? Date.now() - 7  * 24 * 3600 * 1000 :
      dr === '30d' ? Date.now() - 30 * 24 * 3600 * 1000 : 0;

    return this.allRows()
      .filter(row => {
        if (cutoff && new Date(row.loggedAt).getTime() < cutoff) return false;
        if (q && !`${row.shortWoid} ${row.shortLogId} ${row.eventType}`.toLowerCase().includes(q)) return false;
        return true;
      })
      .sort((a, b) => new Date(b.loggedAt).getTime() - new Date(a.loggedAt).getTime()); // newest first
  });

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize()))
  );

  readonly paged = computed<ProductionLogRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize();
    return this.filtered().slice(start, start + this.pageSize());
  });

  readonly totalCount    = computed(() => this.allRows().length);
  readonly shownCount    = computed(() => this.filtered().length);
  // totalProduced and totalScrap aggregate the filtered results for the summary bar
  readonly totalProduced = computed(() =>
    this.filtered().reduce((sum, r) => sum + r.qtyProduced, 0)
  );
  readonly totalScrap = computed(() =>
    this.filtered().reduce((sum, r) => sum + r.scrapQty, 0)
  );

  // ── Lifecycle ────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  // forkJoin loads logs, WOs, and operations in parallel
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    forkJoin({
      logs:   this.svc.getProductionLogs(),
      orders: this.svc.getWorkOrders(),
      ops:    this.svc.getOperations(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ // auto-unsubscribe on destroy
      next: ({ logs, orders, ops }) => {
        this.allRows.set(logs);
        // Only show WOs that are active (Released or In Progress) in the form dropdown
        this.workOrders.set(
          orders.filter(wo => wo.status === 'Released' || wo.status === 'In Progress')
        );
        this.allOps.set(ops);
        this.isLoading.set(false);
        this.currentPage.set(1);
      },
      error: () => {
        this.errorMsg.set('Failed to load production logs. Check if the WorkExecution service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Modal ────────────────────────────────────────────────────
  openModal(): void {
    this.formWoid.set('');
    this.formOpId.set('');
    this.formEventType.set('Output');
    this.formQtyProduced.set(1);
    this.formScrapQty.set(0);
    this.formNotes.set('');
    this.modalError.set('');
    this.isSubmitting.set(false);
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
    this.isSubmitting.set(false);
  }

  // Reset operation selection when WO changes
  onWoChange(woid: string): void {
    this.formWoid.set(woid);
    this.formOpId.set('');
  }

  submitLog(): void {
    if (this.isSubmitting()) return;

    if (!this.formWoid()) {
      this.modalError.set('Please select a Work Order.');
      return;
    }
    if (!this.formOpId()) {
      this.modalError.set('Please select an Operation.');
      return;
    }
    if (this.isOutputEvent() && this.formQtyProduced() <= 0) {
      this.modalError.set('Qty Produced must be at least 1.');
      return;
    }

    // Build DetailsJSON based on event type — Output events include qty; others just notes
    let detailsJSON: string | null = null;
    if (this.isOutputEvent()) {
      detailsJSON = JSON.stringify({
        qtyProduced: this.formQtyProduced(),
        scrapQty:    this.formScrapQty(),
        ...(this.formNotes() ? { notes: this.formNotes() } : {}),
      });
    } else if (this.formNotes()) {
      detailsJSON = JSON.stringify({ notes: this.formNotes() });
    }

    const userId = this.auth.user()?.userId; // safe navigation if null
    if (!userId) {
      this.modalError.set('Unable to identify current user. Please re-login.');
      return;
    }

    this.isSubmitting.set(true);
    this.modalError.set('');

    this.svc.createProductionLog({
      WOID:          this.formWoid(),
      OpID:          this.formOpId(),
      EventType:     this.formEventType(),
      DetailsJSON:   detailsJSON,
      PerformedByFK: userId,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ // auto-unsubscribe on destroy
      next: () => {
        this.toast.success('Production log submitted successfully.');
        this.closeModal();
        this.fetch();
      },
      error: (err) => {
        const msg = err?.error?.message || err?.error?.title || 'Failed to submit log.'; // safe navigation if null
        this.modalError.set(msg);
        this.isSubmitting.set(false);
      },
    });
  }

  // ── Filters / Pagination ─────────────────────────────────────
  resetFilters(): void {
    this.search.set('');
    this.dateRange.set('all');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  trackByLogId(_: number, row: ProductionLogRow): string { return row.logID; }
}
