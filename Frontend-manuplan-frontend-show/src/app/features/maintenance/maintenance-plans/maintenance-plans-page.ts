import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { MaintenanceService, PlanRow, CreatePlanDto, WorkCenterLite } from '../maintenance.service';
import { AuthService }  from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch, IconPlus,
  IconTool, IconClock, IconTrash,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

interface PlanForm {
  workCenterID:  string;
  frequencyDays: number | null;
  taskListJSON:  string;
  nextDueAt:     string;
}

@Component({
  selector:    'app-maintenance-plans-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './maintenance-plans-page.html',
  styleUrl:    './maintenance-plans-page.scss',
})
export class MaintenancePlansPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(MaintenanceService);  // plan CRUD API
  private readonly toast      = inject(ToastService);        // show success/error toasts
  private readonly destroyRef = inject(DestroyRef);          // triggers cleanup on destroy
  readonly auth               = inject(AuthService);         // current user + role

  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    plus:    IconPlus,
    tool:    IconTool,
    clock:   IconClock,
    trash:   IconTrash,
  };

  // ── State ────────────────────────────────────────────────────
  readonly allRows      = signal<PlanRow[]>([]);           // full unfiltered plan list
  readonly workCenters  = signal<WorkCenterLite[]>([]);    // used to resolve WC names in rows
  readonly isLoading    = signal(true);
  readonly errorMsg     = signal('');
  readonly search       = signal('');                      // text filter bound to search input
  readonly statusFilter = signal<string>('All');           // All / Active / Inactive / Overdue

  // ── Create Modal ──────────────────────────────────────────────
  readonly showCreate = signal(false);
  readonly isSaving   = signal(false);
  readonly formError  = signal('');

  // ── Delete Modal ──────────────────────────────────────────────
  readonly showDelete   = signal(false);
  readonly isDeleting   = signal(false);
  readonly planToDelete = signal<PlanRow | null>(null); // holds the row selected for deletion

  // taskListJSON defaults to empty JSON array — backend expects this structure
  readonly form = signal<PlanForm>({
    workCenterID:  '',
    frequencyDays: null,
    taskListJSON:  '[]',
    nextDueAt:     '',
  });

  // ── Access control ────────────────────────────────────────────
  readonly canCreate = computed(() => {
    const r = this.auth.user()?.role ?? ''; // safe navigation if null / fallback if null
    return ['Admin', 'Maintenance', 'Supervisor'].includes(r);
  });

  readonly canDelete = computed(() => this.auth.user()?.role === 'Admin'); // safe navigation if null

  // ── Computed ─────────────────────────────────────────────────
  // wcMap resolves workCenterID → name for display without per-row lookups
  readonly wcMap = computed<Record<string, string>>(() => {
    const m: Record<string, string> = {};
    this.workCenters().forEach(wc => { m[wc.workCenterID] = wc.name; });
    return m;
  });

  // resolvedRows injects workCenterName into each PlanRow after WC list loads
  readonly resolvedRows = computed<PlanRow[]>(() => {
    const map = this.wcMap();
    return this.allRows().map(r => ({
      ...r,
      workCenterName: map[r.workCenterID] ?? r.workCenterID, // fallback to ID if name not found
    }));
  });

  readonly filtered = computed<PlanRow[]>(() => {
    const q  = this.search().toLowerCase().trim();
    const st = this.statusFilter();
    return this.resolvedRows().filter(row => {
      if (st === 'Active'   && row.status.toLowerCase() !== 'active')  return false;
      if (st === 'Inactive' && row.status.toLowerCase() === 'active')  return false;
      if (st === 'Overdue'  && !row.isOverdue)                         return false;
      if (q && !`${row.shortId} ${row.workCenterName} ${row.taskList}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly overdueCount = computed(() =>
    this.allRows().filter(r => r.isOverdue && r.status.toLowerCase() === 'active').length
  );

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.getWorkCenters().pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
      .subscribe(wcs => this.workCenters.set(wcs));
    this.fetch();
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getPlans().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => { this.allRows.set(rows); this.isLoading.set(false); },
      error: () => {
        this.errorMsg.set('Failed to load maintenance plans. Check if the Maintenance service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Modal ─────────────────────────────────────────────────────
  openCreate(): void {
    this.form.set({ workCenterID: '', frequencyDays: null, taskListJSON: '[]', nextDueAt: '' });
    this.formError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isSaving()) return;
    this.showCreate.set(false);
  }

  openDelete(row: PlanRow): void {
    this.planToDelete.set(row);
    this.showDelete.set(true);
  }

  closeDelete(): void {
    if (this.isDeleting()) return;
    this.showDelete.set(false);
    this.planToDelete.set(null);
  }

  confirmDelete(): void {
    const plan = this.planToDelete();
    if (!plan || this.isDeleting()) return;

    this.isDeleting.set(true);
    this.svc.deletePlan(Number(plan.planID)).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`Plan ${plan.shortId} deleted.`);
        this.isDeleting.set(false);
        this.showDelete.set(false);
        this.planToDelete.set(null);
        this.fetch();
      },
      error: (err) => {
        this.toast.error(err?.error?.message ?? `Failed to delete ${plan.shortId}.`); // safe navigation if null / fallback if null
        this.isDeleting.set(false);
      },
    });
  }

  submitCreate(): void {
    const f = this.form();
    if (!f.workCenterID)                          { this.formError.set('Work center is required.');          return; }
    if (!f.frequencyDays || f.frequencyDays < 1)  { this.formError.set('Frequency must be at least 1 day.'); return; }
    if (!f.nextDueAt)                             { this.formError.set('Next due date is required.');         return; }

    this.isSaving.set(true);
    this.formError.set('');

    const dto: CreatePlanDto = {
      workCenterID:  f.workCenterID,
      frequencyDays: f.frequencyDays,
      taskListJSON:  f.taskListJSON || '[]',   // fallback to empty array if blank
      nextDueAt:     new Date(f.nextDueAt).toISOString(),
      status:        'Active',
    };

    this.svc.createPlan(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        const wcName = this.wcMap()[f.workCenterID] ?? f.workCenterID;
        this.toast.success(`Maintenance plan for "${wcName}" created.`);
        this.isSaving.set(false);
        this.showCreate.set(false);
        this.fetch();
      },
      error: (err) => {
        this.formError.set(err?.error?.message ?? 'Failed to create maintenance plan.'); // safe navigation if null / fallback if null
        this.isSaving.set(false);
      },
    });
  }

  // ── Helpers ──────────────────────────────────────────────────
  // Returns a human-readable due date label with urgency context
  dueLabel(row: PlanRow): string {
    if (row.daysUntilDue == null) return row.nextDueAt;
    if (row.isOverdue)            return `Overdue by ${Math.abs(row.daysUntilDue)}d`;
    if (row.daysUntilDue === 0)   return 'Due today';
    if (row.daysUntilDue <= 7)    return `Due in ${row.daysUntilDue}d`;
    return row.nextDueAt;
  }

  dueClass(row: PlanRow): string {
    if (row.isOverdue)                                       return 'due-overdue';
    if (row.daysUntilDue !== null && row.daysUntilDue <= 7) return 'due-soon';
    return 'due-ok';
  }

  trackByPlan(_: number, row: PlanRow): string { return row.planID; }

  patchForm(patch: Partial<PlanForm>): void {
    this.form.update(f => ({ ...f, ...patch }));
  }
}
