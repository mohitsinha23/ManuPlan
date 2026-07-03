import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { QualityService, ResultRow, PlanRow, CreateResultDto } from '../quality.service';
import { WorkExecutionService, WorkOrderRow } from '../../../core/services/work-execution.service';
import { InventoryService, MovementRow } from '../../inventory/inventory.service';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch,
  IconClipboardList, IconPlus,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// Local form shape used in the record-result modal
interface ResultForm {
  planID:       string;
  woid:         string;
  lotBatch:     string;
  inspectedQty: number | null;
  passedQty:    number | null;
  failedQty:    number | null;
  notes:        string;
}

@Component({
  selector:    'app-inspection-results-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './inspection-results-page.html',
  styleUrl:    './inspection-results-page.scss',
})
export class InspectionResultsPage implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly svc        = inject(QualityService);         // quality data API
  private readonly weSvc      = inject(WorkExecutionService);   // work order lookup
  private readonly invSvc     = inject(InventoryService);       // inventory movements for lot-batch auto-fill
  private readonly destroyRef = inject(DestroyRef);             // used to cancel subscriptions on destroy
  private readonly toast      = inject(ToastService);           // in-app notification toasts
  readonly auth               = inject(AuthService);            // current user role

  readonly workOrders = signal<WorkOrderRow[]>([]);
  // Movements fetched to auto-fill lot batch when a WO is selected
  readonly movements  = signal<MovementRow[]>([]);

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    results: IconClipboardList,
    plus:    IconPlus,
  };

  // ── State signals ─────────────────────────────────────────────────────────
  readonly allRows      = signal<ResultRow[]>([]);
  readonly plans        = signal<PlanRow[]>([]);
  readonly isLoading    = signal(true);
  readonly errorMsg     = signal('');
  readonly search       = signal('');
  readonly verdictFilter = signal<string>('All');
  readonly currentPage  = signal(1);
  readonly pageSize     = 20;

  // ── Modal state signals ───────────────────────────────────────────────────
  readonly showCreate  = signal(false);
  readonly isCreating  = signal(false);
  readonly resultForm  = signal<ResultForm>(this.emptyForm());
  readonly createError = signal('');

  // ── Computed ──────────────────────────────────────────────────────────────
  readonly filtered = computed<ResultRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const v = this.verdictFilter();
    return this.allRows().filter(row => {
      if (v !== 'All' && row.verdict.toLowerCase() !== v.toLowerCase()) return false;
      if (q && !`${row.shortWoid} ${row.shortPlanId} ${row.shortId}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize))
  );

  // Slices filtered results to the current page window
  readonly paged = computed<ResultRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    return this.filtered().slice(start, start + this.pageSize);
  });

  readonly passCount = computed(() =>
    this.allRows().filter(r => r.verdict === 'Pass').length
  );

  readonly failCount = computed(() =>
    this.allRows().filter(r => r.verdict === 'Fail').length
  );

  // liveYield updates in real-time as the user fills in passed/failed quantities
  readonly liveYield = computed(() => {
    const f = this.resultForm();
    const total = (f.passedQty ?? 0) + (f.failedQty ?? 0);
    if (total <= 0) return 0;
    return Math.round(((f.passedQty ?? 0) / total) * 100);
  });

  // Only Admin, Quality, and Operator roles may record inspection results
  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'quality' || r === 'operator';
  });

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    this.loadPlans();
    this.weSvc.getWorkOrders().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: rows => this.workOrders.set(rows) });
    // Movements used to auto-resolve a WO's produced lot batch
    this.invSvc.getMovements().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: rows => this.movements.set(rows) });
  }

  /** When a WO is selected, auto-fill the lot batch it produced (WOCompletion movement). */
  onWoChange(woid: string): void {
    const f = this.resultForm();
    f.woid = woid;
    if (!woid) { f.lotBatch = ''; return; }
    const wid = woid.toLowerCase();
    // Find the WOCompletion movement for this WO — its lotBatch is the produced lot
    const completion = this.movements().find(
      m => (m.referenceID ?? '').toLowerCase() === wid && m.reason === 'WOCompletion' // safe navigation if null
    );
    if (completion && completion.lotBatch && completion.lotBatch !== '—') {
      f.lotBatch = completion.lotBatch;
    }
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getResults().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
        this.currentPage.set(1);
      },
      error: () => {
        this.errorMsg.set('Failed to load inspection results. Check if the Quality service is running.');
        this.isLoading.set(false);
      },
    });
  }

  private loadPlans(): void {
    this.svc.getPlans().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: plans => this.plans.set(plans) });
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  // ── Create Modal ──────────────────────────────────────────────────────────

  openCreate(): void {
    this.resultForm.set(this.emptyForm());
    this.createError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isCreating()) return;
    this.showCreate.set(false);
  }

  isFormValid(): boolean {
    const f = this.resultForm();
    if (!f.planID) return false;
    const total = (f.passedQty ?? 0) + (f.failedQty ?? 0);
    // inspectedQty must be >= passed + failed (can't report more results than items inspected)
    return total > 0 && (f.inspectedQty ?? 0) >= total;
  }

  submitCreate(): void {
    if (!this.isFormValid() || this.isCreating()) return;
    const f = this.resultForm();
    const dto: CreateResultDto = {
      planID:       f.planID,
      woid:         f.woid || undefined,
      // Lot batch = the actual inventory lot being inspected. When provided,
      // a failed inspection's auto lot-hold can match the real inventory record.
      sampleID:     f.lotBatch.trim() || undefined,
      inspectorFK:  this.auth.user()?.userId ?? '',   // safe navigation if null
      inspectedQty: f.inspectedQty!,
      passedQty:    f.passedQty!,
      failedQty:    f.failedQty!,
      notes:        f.notes || undefined,
    };

    this.isCreating.set(true);
    this.createError.set('');

    this.svc.createResult(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isCreating.set(false);
        this.showCreate.set(false);
        this.toast.success('Inspection result recorded');
        this.fetch();
      },
      error: (err: any) => {
        this.isCreating.set(false);
        this.createError.set(err?.error?.message ?? err?.error?.title ?? 'Failed to record result'); // fallback if null
      },
    });
  }

  yieldClass(pct: number): string {
    if (pct >= 95) return 'yield-good';
    if (pct >= 70) return 'yield-mid';
    return 'yield-low';
  }

  private emptyForm(): ResultForm {
    return { planID: '', woid: '', lotBatch: '', inspectedQty: null, passedQty: null, failedQty: null, notes: '' };
  }

  trackByResult(_: number, row: ResultRow): string { return row.resultID; }
}
