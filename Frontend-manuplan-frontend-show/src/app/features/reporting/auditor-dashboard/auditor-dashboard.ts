import { Component, OnInit, inject, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { ReportingService, ReportRow, KPIRow } from '../reporting.service';
import { AuthService } from '../../../core/auth/auth.service';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card } from '../../../shared/components/card/card';
import { Pill, PillVariant } from '../../../shared/components/pill/pill';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconReport, IconChartLine, IconClipboardCheck, IconCalendarStats,
  IconDownload, IconReportAnalytics, IconArrowRight,
} from '@tabler/icons-angular';

@Component({
  selector:    'app-auditor-dashboard',
  standalone:  true,
  templateUrl: './auditor-dashboard.html',
  styleUrl:    './auditor-dashboard.scss',
  imports:     [CommonModule, TablerIconComponent, KpiCard, Card, Pill, TranslocoModule],
})
export class AuditorDashboard implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc    = inject(ReportingService);  // reporting data service (signals)
  readonly auth   = inject(AuthService);       // current user info
  readonly router = inject(Router);            // navigate to sub-pages

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    report:     IconReport,
    kpi:        IconChartLine,
    package:    IconClipboardCheck,
    calendar:   IconCalendarStats,
    download:   IconDownload,
    generate:   IconReportAnalytics,
    arrow:      IconArrowRight,
  };

  // Time-of-day greeting — computed so it reflects the actual login time
  readonly greeting = computed(() => {
    const hour = new Date().getHours();
    if (hour < 12) return 'Good morning';
    if (hour < 17) return 'Good afternoon';
    return 'Good evening';
  });

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    // loadDashboard fetches Reports, KPIs, and Packages in parallel and stores results in signals
    this.svc.loadDashboard();
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  // Maps report scope to a Pill colour variant for the dashboard table
  scopeVariant(scope: string): PillVariant {
    const v = (scope ?? '').toLowerCase();
    if (v === 'production') return 'info';
    if (v === 'quality')    return 'success';
    if (v === 'inventory')  return 'warning';
    if (v === 'finance')    return 'danger';
    return 'info';
  }

  kpiVariant(status: KPIRow['status']): PillVariant {
    if (status === 'Above Target') return 'success';
    if (status === 'On Target')    return 'success';
    if (status === 'Below Target') return 'warning';
    return 'info';
  }

  // ── Navigation ────────────────────────────────────────────────────────────
  goReports(): void  { this.router.navigate(['/reports']); }
  goKpis(): void     { this.router.navigate(['/kpis']); }
  goPackages(): void { this.router.navigate(['/audit-packages']); }
}
