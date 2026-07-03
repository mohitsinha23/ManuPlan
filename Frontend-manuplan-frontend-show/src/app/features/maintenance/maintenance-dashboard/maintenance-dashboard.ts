import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { Router }       from '@angular/router';
import { forkJoin }     from 'rxjs';
import { MaintenanceService, PlanRow, MwoRow, MaintenanceKpis } from '../maintenance.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconTool,
  IconClock, IconAlertOctagon, IconBolt,
} from '@tabler/icons-angular';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector:    'app-maintenance-dashboard',
  standalone:  true,
  imports:     [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
  templateUrl: './maintenance-dashboard.html',
  styleUrl:    './maintenance-dashboard.scss',
})
export class MaintenanceDashboard implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(MaintenanceService);  // plans + MWO API + KPI builder
  private readonly destroyRef = inject(DestroyRef);          // triggers cleanup on destroy
  private readonly router     = inject(Router);              // programmatic navigation
  readonly auth               = inject(AuthService);         // current user + role

  readonly icons = {
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    tool:     IconTool,
    clock:    IconClock,
    overdue:  IconAlertOctagon,
    breakdown: IconBolt,
  };

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── State ────────────────────────────────────────────────────
  readonly isLoading   = signal(true);
  readonly errorMsg    = signal('');
  readonly kpis        = signal<MaintenanceKpis | null>(null); // null until first fetch completes
  readonly overduePlans = signal<PlanRow[]>([]);               // top 5 most overdue active plans
  readonly activeMWOs  = signal<MwoRow[]>([]);                 // top 5 reported or in-progress MWOs

  // ── Lifecycle ────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  // forkJoin fetches plans and MWOs in parallel; KPIs are computed client-side
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');

    forkJoin({
      plans: this.svc.getPlans(),
      mwos:  this.svc.getMWOs(),
    }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: ({ plans, mwos }) => {
        this.kpis.set(this.svc.buildKpis(plans, mwos));
        // Sort by daysUntilDue so the most overdue plans appear first
        this.overduePlans.set(
          plans
            .filter(p => p.isOverdue && p.status.toLowerCase() === 'active')
            .sort((a, b) => (a.daysUntilDue ?? 0) - (b.daysUntilDue ?? 0))
            .slice(0, 5) // show at most 5 in the dashboard widget
        );
        this.activeMWOs.set(
          mwos
            .filter(w => w.status.toLowerCase() === 'reported' || w.status.toLowerCase() === 'inprogress')
            .slice(0, 5) // show at most 5 in the dashboard widget
        );
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load Maintenance data. Check if the Maintenance service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Navigation ────────────────────────────────────────────────
  goToPlans()  { this.router.navigate(['/maintenance-plans']);  }
  goToOrders() { this.router.navigate(['/maintenance-orders']); }

  // ── Helpers ──────────────────────────────────────────────────
  priorityClass(variant: string): string { return `pri-${variant}`; }    // CSS class for priority badge
  statusClass(variant: string): string   { return `status-${variant}`; } // CSS class for status badge
  absVal(n: number): number              { return Math.abs(n); }          // strips negative sign for overdue days
}
