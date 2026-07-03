import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import {
  CostingService, GLExportLineDto, VarianceDto, ScrapRateDto, CostSummaryDto,
  WorkOrderLite,
} from '../costing.service';
import {
  TablerIconComponent,
  IconDownload, IconRefresh, IconChartPie, IconReport,
  IconCalculator, IconCalendarStats, IconFileExport, IconScale,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

// Tab identifiers for the four report types on this page
type ReportTab = 'variance' | 'gl' | 'scrapRate' | 'summary';

@Component({
  selector:    'app-costing-reports-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, TranslocoModule],
  templateUrl: './costing-reports-page.html',
  styleUrl:    './costing-reports-page.scss',
})
export class CostingReportsPage implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc  = inject(CostingService);  // costing data service (signals)
  readonly auth = inject(AuthService);     // current user role

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly iconDownload = IconDownload;
  readonly iconRefresh  = IconRefresh;
  readonly iconReports  = IconChartPie;
  readonly iconReport   = IconReport;
  readonly iconCalc     = IconCalculator;
  readonly iconCalendar = IconCalendarStats;
  readonly iconExport   = IconFileExport;
  readonly iconScale    = IconScale;

  // ── Tab & date range signals ───────────────────────────────────────────────
  activeTab = signal<ReportTab>('summary');

  // Date range (shared across tabs)
  rangeFrom = signal<string>(this.defaultFrom());
  rangeTo   = signal<string>(this.defaultTo());

  // ── Variance state ────────────────────────────────────────────────────────
  varianceWOID:   string = '';
  varianceStdCost: number = 0;
  varianceLoading = signal(false);
  varianceResult  = signal<VarianceDto | null>(null);

  // ── GL export state ───────────────────────────────────────────────────────
  glLoading = signal(false);
  glLines   = signal<GLExportLineDto[]>([]);

  // ── Scrap rate state ──────────────────────────────────────────────────────
  scrapRateLoading = signal(false);
  scrapRateResult  = signal<ScrapRateDto | null>(null);

  // ── Cost summary state ────────────────────────────────────────────────────
  summaryLoading = signal(false);
  summaryResult  = signal<CostSummaryDto | null>(null);

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    // Reuse pcData (loaded by CostingService) for WO dropdown if it's empty.
    if (!this.svc.pcData()) this.svc.loadProductionCosts();
    this.runSummary();
  }

  // Only fetch data for a tab if it hasn't been loaded yet — avoids redundant calls
  setTab(t: ReportTab): void {
    this.activeTab.set(t);
    if (t === 'summary'   && !this.summaryResult())  this.runSummary();
    if (t === 'scrapRate' && !this.scrapRateResult()) this.runScrapRate();
    if (t === 'gl'        && !this.glLines().length) this.runGl();
  }

  get availableWOs(): WorkOrderLite[] { return this.svc.pcData()?.workOrders ?? []; } // safe navigation if null

  workOrderLabel(w: WorkOrderLite): string {
    return `WO-${w.woid.replace(/-/g,'').slice(-6).toUpperCase()} · ${w.productTitle ?? '—'}`; // safe navigation if null
  }

  // ── Date helpers ──────────────────────────────────────────────────────────
  private defaultFrom(): string {
    const d = new Date(); d.setDate(d.getDate() - 30);
    return d.toISOString().slice(0,10);
  }
  private defaultTo(): string {
    return new Date().toISOString().slice(0,10);
  }
  // Converts date-picker value (yyyy-MM-dd) to ISO timestamps for the API
  private fromISO(): string | undefined { return this.rangeFrom() ? `${this.rangeFrom()}T00:00:00Z` : undefined; }
  private toISO():   string | undefined { return this.rangeTo()   ? `${this.rangeTo()}T23:59:59Z`   : undefined; }

  // ── Runners ───────────────────────────────────────────────────────────────
  runSummary(): void {
    this.summaryLoading.set(true);
    this.svc.costSummary(this.fromISO(), this.toISO()).subscribe({
      next: r => { this.summaryResult.set(r); this.summaryLoading.set(false); },
      error: () => this.summaryLoading.set(false),
    });
  }

  runScrapRate(): void {
    this.scrapRateLoading.set(true);
    this.svc.scrapRate(this.fromISO(), this.toISO()).subscribe({
      next: r => { this.scrapRateResult.set(r); this.scrapRateLoading.set(false); },
      error: () => this.scrapRateLoading.set(false),
    });
  }

  runGl(): void {
    this.glLoading.set(true);
    this.svc.glExport(this.fromISO(), this.toISO()).subscribe({
      next: r => { this.glLines.set(r ?? []); this.glLoading.set(false); },  // fallback if null
      error: () => this.glLoading.set(false),
    });
  }

  runVariance(): void {
    if (!this.varianceWOID) return;
    this.varianceLoading.set(true);
    this.svc.variance(this.varianceWOID, Number(this.varianceStdCost) || 0).subscribe({
      next: r => { this.varianceResult.set(r); this.varianceLoading.set(false); },
      error: () => this.varianceLoading.set(false),
    });
  }

  runAllForRange(): void {
    this.runSummary();
    this.runScrapRate();
    this.runGl();
  }

  // ── Exports ───────────────────────────────────────────────────────────────
  exportGl(): void {
    const lines = this.glLines();
    if (!lines.length) return;
    const headers = ['WO', 'GL Account', 'Cost Type', 'Amount', 'Posted At'];
    const csv = [
      headers.join(','),
      ...lines.map(l => [
        l.woid.replace(/-/g,'').slice(-6).toUpperCase(),
        l.glAccount, l.costType, l.amount,
        new Date(l.postedAt).toISOString(),
      ].join(',')),
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `gl-export-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  shortWO(woid: string): string {
    return (woid ?? '').replace(/-/g,'').slice(-6).toUpperCase();
  }

  // Positive variance = actual > standard = over budget (displayed as red)
  varianceTone(): 'pos' | 'neg' | 'neutral' {
    const v = this.varianceResult()?.variance ?? 0; // safe navigation if null
    if (v > 0) return 'neg';   // actual > standard → over budget
    if (v < 0) return 'pos';   // under budget
    return 'neutral';
  }

  fmt(v: number | null | undefined): string { return this.svc.fmtMoney(v ?? 0); }     // fallback if null
  fmtPct(v: number | null | undefined, frac = 2): string { return this.svc.fmtPct(v ?? 0, frac); } // fallback if null
}
