import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/toast/toast.service';
import {
  SupervisorService,
  SupervisorDashboardData,
  SupervisorWorkOrderRow,
  WorkCenterRow,
} from './supervisor.service';
import {
  TablerIconComponent,
  IconClipboardList, IconTool, IconAlertTriangle,
  IconBuilding, IconRefresh, IconSend,
} from '@tabler/icons-angular';
import { KpiCard } from '../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector: 'app-supervisor-dashboard',
  standalone: true,
  templateUrl: './supervisor-dashboard.html',
  styleUrl: './supervisor-dashboard.scss',
  imports: [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
})
export class SupervisorDashboard implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly supervisorSvc = inject(SupervisorService);  // loads supervisor-scoped dashboard data
  private readonly destroyRef    = inject(DestroyRef);         // triggers cleanup on destroy
  private readonly router        = inject(Router);             // programmatic navigation
  private readonly toast         = inject(ToastService);       // show success/error toasts
  readonly auth                  = inject(AuthService);        // current user + role

  readonly icons = {
    orders:  IconClipboardList,
    ops:     IconTool,
    alert:   IconAlertTriangle,
    centers: IconBuilding,
    refresh: IconRefresh,
    release: IconSend,
  };

  // ── State ───────────────────────────────────────────────────
  readonly isLoading  = signal(true);
  readonly errorMsg   = signal('');
  // Tracks WO IDs currently being released to prevent double-clicks
  readonly updatingIds = signal(new Set<string>());

  readonly workOrders  = signal<SupervisorWorkOrderRow[]>([]); // top 10 WOs for supervisor view
  readonly workCenters = signal<WorkCenterRow[]>([]);           // top 8 WCs sorted by activity

  readonly activeWorkOrders  = signal(0);
  readonly opsInProgress     = signal(0);
  readonly overdueWorkOrders = signal(0);
  readonly activeCenters     = signal(0);

  // ── Computed ────────────────────────────────────────────────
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

    this.supervisorSvc.loadDashboard().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: (data: SupervisorDashboardData) => {
        this.workOrders.set(data.workOrders);
        this.workCenters.set(data.workCenters);
        this.activeWorkOrders.set(data.kpis.activeWorkOrders);
        this.opsInProgress.set(data.kpis.opsInProgress);
        this.overdueWorkOrders.set(data.kpis.overdueWorkOrders);
        this.activeCenters.set(data.kpis.activeCenters);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load dashboard. Check if the WorkExecution and Capacity services are running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── WO Status Actions ────────────────────────────────────────

  isUpdating(woid: string): boolean {
    return this.updatingIds().has(woid);
  }

  /** Supervisor: release a Draft WO → Released */
  releaseWo(wo: SupervisorWorkOrderRow): void {
    if (this.isUpdating(wo.woid)) return;

    // Add to the in-flight set so the Release button disables immediately
    const ids = new Set(this.updatingIds());
    ids.add(wo.woid);
    this.updatingIds.set(ids);

    this.supervisorSvc.updateWorkOrderStatus(wo.woid, 'Released').pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        const done = new Set(this.updatingIds());
        done.delete(wo.woid);
        this.updatingIds.set(done);
        this.toast.success(`Work order ${wo.shortId} released to production floor`);
        this.fetch();
      },
      error: () => {
        const done = new Set(this.updatingIds());
        done.delete(wo.woid);
        this.updatingIds.set(done);
        this.toast.error(`Failed to release ${wo.shortId}`);
      },
    });
  }

  goToWorkOrders()  { this.router.navigate(['/work-orders']); }
  goToOperations()  { this.router.navigate(['/work-operations']); }
  goToWorkCenters() { this.router.navigate(['/work-centers']); }

  // trackBy functions prevent unnecessary DOM re-renders on list refresh
  trackByWoid(_: number, row: SupervisorWorkOrderRow): string { return row.woid; }
  trackByWcId(_: number, row: WorkCenterRow):          string { return row.workCenterID; }
}
