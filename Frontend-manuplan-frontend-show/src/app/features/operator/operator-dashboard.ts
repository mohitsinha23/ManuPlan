import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/toast/toast.service';
import { OperatorService, OperatorDashboardData, WorkOrderRow, OperationRow } from './operator.service';
import {
  TablerIconComponent,
  IconClipboardList, IconTool, IconCheck, IconChartLine,
  IconRefresh, IconAlertTriangle, IconPlayerPlay,
} from '@tabler/icons-angular';
import { KpiCard } from '../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector: 'app-operator-dashboard',
  standalone: true,
  templateUrl: './operator-dashboard.html',
  styleUrl: './operator-dashboard.scss',
  imports: [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
})
export class OperatorDashboard implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly operatorSvc = inject(OperatorService);   // loads operator-scoped dashboard data
  private readonly destroyRef  = inject(DestroyRef);        // triggers cleanup on destroy
  private readonly router      = inject(Router);            // programmatic navigation
  private readonly toast       = inject(ToastService);      // show success/error toasts
  readonly auth                = inject(AuthService);       // current user + role

  readonly icons = {
    orders:  IconClipboardList,
    ops:     IconTool,
    check:   IconCheck,
    logs:    IconChartLine,
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    start:   IconPlayerPlay,
    complete:IconCheck,
  };

  // ── State ───────────────────────────────────────────────────
  readonly isLoading   = signal(true);
  readonly errorMsg    = signal('');
  // Tracks WO IDs currently being updated to prevent double-clicks
  readonly updatingIds = signal(new Set<string>());

  readonly workOrders = signal<WorkOrderRow[]>([]);   // operator's active work orders
  readonly operations = signal<OperationRow[]>([]);   // operations assigned to this operator

  readonly activeWorkOrders  = signal(0);
  readonly operationsPending = signal(0);
  readonly completedToday    = signal(0);
  readonly logsToday         = signal(0);

  // ── Computed ────────────────────────────────────────────────
  readonly overdueCount = computed(() =>
    this.workOrders().filter(wo => wo.overdue).length
  );

  // Time-based greeting resolved at render time
  readonly greetingKey = computed(() => {
    const hour = new Date().getHours();
    if (hour < 12) return 'dashboard.greetMorning';
    if (hour < 17) return 'dashboard.greetAfternoon';
    return 'dashboard.greetEvening';
  });

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── Lifecycle ───────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');

    this.operatorSvc.loadDashboard().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: (data: OperatorDashboardData) => {
        this.workOrders.set(data.workOrders);
        this.operations.set(data.operations);
        this.activeWorkOrders.set(data.kpis.activeWorkOrders);
        this.operationsPending.set(data.kpis.operationsPending);
        this.completedToday.set(data.kpis.completedToday);
        this.logsToday.set(data.kpis.logsToday);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load dashboard. Check if the WorkExecution service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── WO Status Actions ────────────────────────────────────────

  isUpdating(woid: string): boolean {
    return this.updatingIds().has(woid);
  }

  /** Returns the next action available for the given status, or null */
  nextAction(status: string): { label: string; newStatus: string } | null {
    if (status === 'Released')    return { label: 'Start',    newStatus: 'InProgress' };
    if (status === 'In Progress') return { label: 'Complete', newStatus: 'Completed'  };
    return null;
  }

  /** Operator: start (Released→InProgress) or complete (InProgress→Completed) */
  changeStatus(wo: WorkOrderRow, newStatus: string, label: string): void {
    if (this.isUpdating(wo.woid)) return;

    // Add to the in-flight set so the button disables immediately
    const ids = new Set(this.updatingIds());
    ids.add(wo.woid);
    this.updatingIds.set(ids);

    this.operatorSvc.updateWorkOrderStatus(wo.woid, newStatus).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        const done = new Set(this.updatingIds());
        done.delete(wo.woid);
        this.updatingIds.set(done);
        this.toast.success(`Work order ${wo.shortId} ${label === 'Start' ? 'started' : 'completed'}`);
        this.fetch();
      },
      error: () => {
        const done = new Set(this.updatingIds());
        done.delete(wo.woid);
        this.updatingIds.set(done);
        this.toast.error(`Failed to update ${wo.shortId}`);
      },
    });
  }

  goToWorkOrders()  { this.router.navigate(['/work-orders']); }
  goToOperations()  { this.router.navigate(['/work-operations']); }
  goToProdLogs()    { this.router.navigate(['/production-logs']); }

  // trackBy functions prevent unnecessary DOM re-renders on list refresh
  trackByWoid(_: number, row: WorkOrderRow):  string { return row.woid; }
  trackByOpId(_: number, row: OperationRow):  string { return row.opID; }
}
