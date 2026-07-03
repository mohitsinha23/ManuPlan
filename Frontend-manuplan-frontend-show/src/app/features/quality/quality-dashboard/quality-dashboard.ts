import { Component, OnInit, signal, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { Router }       from '@angular/router';
import { forkJoin }     from 'rxjs';
import { QualityService, ResultRow, NCRow, QualityKpis } from '../quality.service';
import {
  TablerIconComponent,
  IconShieldCheck, IconClipboardList, IconAlertOctagon, IconRefresh,
  IconAlertTriangle,
} from '@tabler/icons-angular';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector:    'app-quality-dashboard',
  standalone:  true,
  imports:     [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
  templateUrl: './quality-dashboard.html',
  styleUrl:    './quality-dashboard.scss',
})
export class QualityDashboard implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly svc        = inject(QualityService);  // quality data API
  private readonly destroyRef = inject(DestroyRef);      // used to cancel subscriptions on destroy
  private readonly router     = inject(Router);          // navigate to quality sub-pages

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    plans:   IconShieldCheck,
    results: IconClipboardList,
    ncs:     IconAlertOctagon,
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
  };

  // ── State signals ─────────────────────────────────────────────────────────
  readonly isLoading = signal(true);
  readonly errorMsg  = signal('');

  readonly kpis       = signal<QualityKpis | null>(null);
  readonly recentFails = signal<ResultRow[]>([]);   // last 5 failed inspection results
  readonly openNCs     = signal<NCRow[]>([]);        // up to 5 open/under-review NCRs

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  // forkJoin loads plans, results, and NCs in parallel for the dashboard snapshot
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');

    forkJoin({
      plans:   this.svc.getPlans(),
      results: this.svc.getResults(),
      ncs:     this.svc.getNCs(),
    }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: ({ plans, results, ncs }) => {
        this.kpis.set(this.svc.buildKpis(plans, results, ncs));
        this.recentFails.set(
          results
            .filter(r => r.verdict === 'Fail')
            .sort((a, b) => b.inspectedAt.localeCompare(a.inspectedAt))
            .slice(0, 5)
        );
        // Show only actionable NCs (Open + UnderReview)
        this.openNCs.set(
          ncs
            .filter(n => n.status.toLowerCase() === 'open' || n.status.toLowerCase() === 'underreview')
            .slice(0, 5)
        );
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load Quality data. Check if the Quality service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // yieldPct >= 95 is good, 70–94 is marginal, below 70 is failing
  yieldClass(pct: number): string {
    if (pct >= 95) return 'yield-good';
    if (pct >= 70) return 'yield-mid';
    return 'yield-low';
  }

  // ── Navigation ────────────────────────────────────────────────────────────
  goToPlans()   { this.router.navigate(['/inspection-plans']); }
  goToResults() { this.router.navigate(['/inspection-results']); }
  goToNCs()     { this.router.navigate(['/non-conformances']); }
}
