import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import {
  CostingService, ProductionCostRow, ScrapRecordRow, CostSummaryDto, ScrapRateDto,
} from '../costing.service';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconCoin, IconChartBar, IconBuildingBank, IconChartPie,
  IconDownload, IconArrowRight, IconReportAnalytics, IconActivity,
  IconScale,
} from '@tabler/icons-angular';

@Component({
  selector:    'app-finance-dashboard',
  standalone:  true,
  imports:     [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
  templateUrl: './finance-dashboard.html',
  styleUrl:    './finance-dashboard.scss',
})
export class FinanceDashboard implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc    = inject(CostingService);  // costing data service (signals)
  readonly auth   = inject(AuthService);     // current user info
  readonly router = inject(Router);          // navigate to sub-pages

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    coin:       IconCoin,
    scrap:      IconChartBar,
    centers:    IconBuildingBank,
    reports:    IconChartPie,
    download:   IconDownload,
    arrow:      IconArrowRight,
    generate:   IconReportAnalytics,
    activity:   IconActivity,
    scale:      IconScale,
  };

  // summary and rate are fetched separately (30-day rolling window)
  readonly summary  = signal<CostSummaryDto | null>(null);
  readonly rate     = signal<ScrapRateDto | null>(null);
  readonly summaryLoading = signal(true);
  readonly rateLoading    = signal(true);

  // Greeting changes based on time of day
  readonly greeting = computed(() => {
    const hour = new Date().getHours();
    if (hour < 12) return 'Good morning';
    if (hour < 17) return 'Good afternoon';
    return 'Good evening';
  });

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── Derived signals (top 5 rows for recent tables) ────────────────────────
  readonly recentCosts  = computed<ProductionCostRow[]>(() => (this.svc.pcData()?.rows ?? []).slice(0, 5)); // safe navigation if null
  readonly recentScrap  = computed<ScrapRecordRow[]>(() => (this.svc.srData()?.rows ?? []).slice(0, 5));   // safe navigation if null

  readonly activeCostCenters = computed(() => this.svc.ccData()?.activeCount ?? 0); // safe navigation if null
  readonly totalCostCenters  = computed(() => this.svc.ccData()?.totalCount  ?? 0); // safe navigation if null

  readonly totalSpend = computed(() => this.svc.pcData()?.totalSpend ?? 0); // safe navigation if null
  readonly avgSpend   = computed(() => this.svc.pcData()?.avgSpend   ?? 0); // safe navigation if null
  readonly costCount  = computed(() => this.svc.pcData()?.totalCount ?? 0); // safe navigation if null

  readonly scrapTotal = computed(() => this.svc.srData()?.totalImpact ?? 0); // safe navigation if null
  readonly scrapCount = computed(() => this.svc.srData()?.totalCount  ?? 0); // safe navigation if null

  // scrapShare = scrap cost as % of total production spend
  readonly scrapShare = computed(() => {
    const t = this.totalSpend();
    if (t <= 0) return 0;
    return (this.scrapTotal() / t) * 100;
  });

  // Extracts first name from email or display name for the greeting
  get firstName(): string {
    const n = this.auth.user()?.name ?? this.auth.user()?.email ?? ''; // safe navigation if null
    return n.split('@')[0].split(' ')[0] || 'Finance';
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadCostCenters();
    this.svc.loadProductionCosts();
    this.svc.loadScrapRecords();
    this.loadSummary();
    this.loadRate();
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  loadSummary(): void {
    const from = new Date(); from.setDate(from.getDate() - 30);
    this.summaryLoading.set(true);
    this.svc.costSummary(from.toISOString(), new Date().toISOString()).subscribe({
      next: r => { this.summary.set(r); this.summaryLoading.set(false); },
      error: () => this.summaryLoading.set(false),
    });
  }

  loadRate(): void {
    const from = new Date(); from.setDate(from.getDate() - 30);
    this.rateLoading.set(true);
    this.svc.scrapRate(from.toISOString(), new Date().toISOString()).subscribe({
      next: r => { this.rate.set(r); this.rateLoading.set(false); },
      error: () => this.rateLoading.set(false),
    });
  }

  // ── Navigation ────────────────────────────────────────────────────────────
  goCostCenters():     void { this.router.navigate(['/cost-centers']); }
  goProductionCosts(): void { this.router.navigate(['/production-costs']); }
  goScrapRecords():    void { this.router.navigate(['/scrap-records']); }
  goCostingReports():  void { this.router.navigate(['/costing-reports']); }

  // Exports a quick finance snapshot as CSV (summary + scrap rate)
  onExport(): void {
    const s = this.summary();
    const r = this.rate();
    const rows = [
      ['Metric', 'Value'],
      ['Records', s?.recordCount ?? 0],           // safe navigation if null
      ['Total Material', s?.totalMaterialCost ?? 0],
      ['Total Labor',    s?.totalLaborCost ?? 0],
      ['Total Overhead', s?.totalOverheadCost ?? 0],
      ['Total Scrap',    s?.totalScrapCost ?? 0],
      ['Total Cost',     s?.totalCost ?? 0],
      ['Scrap Rate %',   r?.scrapRatePercent ?? 0],
    ];
    const csv = rows.map(r => r.join(',')).join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `finance-snapshot-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  fmt(v: number | null | undefined): string { return this.svc.fmtMoney(v ?? 0); }    // fallback if null
  fmtPct(v: number | null | undefined): string { return this.svc.fmtPct(v ?? 0); }  // fallback if null
}
