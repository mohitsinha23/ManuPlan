import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, Observable, catchError, of } from 'rxjs';
import { environment } from '../../../environments/environment';

// ── Backend DTOs ──────────────────────────────────────────────

export type ReportScope = 'Production' | 'Quality' | 'Inventory' | 'Finance';

export interface ReportResponseDto {
  reportID:       string;
  scope:          ReportScope;
  parametersJSON: string;
  metricsJSON:    string;
  generatedByFK:  string;
  generatedByName: string;
  generatedAt:    string;
  reportURI:      string;
}

export interface KPIDto {
  kPIID:           string;
  name:            string;
  definition:      string;
  targetValue:     number;
  currentValue:    number;
  reportingPeriod: string;
  lastUpdatedAt:   string;
}

// Audit package: a bundled collection of reports and data for a given reporting period
export interface AuditPackageDto {
  packageID:    string;
  periodStart:  string;
  periodEnd:    string;
  contentsJSON: string;
  generatedAt:  string;
  packageURI:   string;
}

// ── Frontend view models ──────────────────────────────────────

export interface ReportRow {
  reportID:        string;
  reportIDShort:   string;
  scope:           ReportScope;
  generatedByName: string;
  generatedAtRaw:  string;
  generatedAtFmt:  string;
  generatedAgo:    string;
  reportURI:       string;
  parametersJSON:  string;
  metricsJSON:     string;
  // parsedMetrics / parsedParams hold the JSON-parsed versions for the detail panel
  parsedMetrics?:  any;
  parsedParams?:   any;
}

export interface KPIRow {
  kpiID:           string;
  kpiIDShort:      string;
  name:            string;
  definition:      string;
  targetValue:     number;
  currentValue:    number;
  // attainmentPct = currentValue / targetValue * 100 — drives the status badge
  attainmentPct:   number;
  status:          'On Target' | 'Below Target' | 'Above Target' | 'Not Set';
  reportingPeriod: string;
  lastUpdatedAt:   string;
  lastUpdatedAgo:  string;
}

export interface AuditPackageRow {
  packageID:      string;
  packageIDShort: string;
  periodStart:    string;
  periodEnd:      string;
  periodStartRaw: string;
  periodEndRaw:   string;
  periodLabel:    string;
  generatedAt:    string;
  generatedAgo:   string;
  packageURI:     string;
  contentsJSON:   string;
}

// Dashboard aggregate snapshot
export interface ReportingDashboardData {
  kpis: {
    totalReports:   number;
    totalKpis:      number;
    totalPackages:  number;
    reportsLast7d:  number;
  };
  recentReports: ReportRow[];
  topKpis:       KPIRow[];
  recentPackages: AuditPackageRow[];
  scopeBreakdown: { scope: ReportScope; count: number }[];
}

// ── Payloads ──────────────────────────────────────────────────

export interface GenerateReportPayload {
  scope:     ReportScope;
  productId?: string;
  dateFrom:  string; // "yyyy-MM-dd" or ISO
  dateTo:    string;
}

export interface KPICreatePayload {
  name:            string;
  definition:      string;
  targetValue:     number;
  currentValue:    number;
  reportingPeriod: string;
}

export type KPIUpdatePayload = KPICreatePayload;

// Snapshot = updating only the currentValue without changing the KPI definition
export interface KPISnapshotPayload {
  currentValue: number;
}

export interface AuditPackageCreatePayload {
  periodStart:  string;
  periodEnd:    string;
  contentsJSON: string;
  packageURI:   string;
}

export type AuditPackageUpdatePayload = AuditPackageCreatePayload;

// ── Service ───────────────────────────────────────────────────

// Signals hold page-level state; components read them directly without local copies
@Injectable({ providedIn: 'root' })
export class ReportingService {

  private readonly http = inject(HttpClient);             // HTTP client for API calls
  private readonly base = environment.api.reporting;      // reporting microservice base URL

  // ── Dashboard state signals ───────────────────────────────────────────────
  readonly dashboardLoading = signal(true);
  readonly dashboardError   = signal<string | null>(null);
  readonly dashboard        = signal<ReportingDashboardData | null>(null);

  // ── Reports page state signals ────────────────────────────────────────────
  readonly reportsLoading = signal(true);
  readonly reportsError   = signal<string | null>(null);
  readonly reports        = signal<ReportRow[]>([]);

  // ── KPIs page state signals ───────────────────────────────────────────────
  readonly kpisLoading = signal(true);
  readonly kpisError   = signal<string | null>(null);
  readonly kpis        = signal<KPIRow[]>([]);

  // ── Audit Packages page state signals ─────────────────────────────────────
  readonly packagesLoading = signal(true);
  readonly packagesError   = signal<string | null>(null);
  readonly packages        = signal<AuditPackageRow[]>([]);

  // ── Dashboard ─────────────────────────────────────────────────────────────
  // Loads all three data types in parallel, then assembles the dashboard snapshot
  loadDashboard(): void {
    this.dashboardLoading.set(true);
    this.dashboardError.set(null);

    forkJoin({
      reports:  this.safeGet<ReportResponseDto[]>(`${this.base}/Reports`, []),
      kpis:     this.safeGet<KPIDto[]>(`${this.base}/KPIs`, []),
      packages: this.safeGet<AuditPackageDto[]>(`${this.base}/AuditPackages`, []),
    }).subscribe({
      next: ({ reports, kpis, packages }) => {
        const reportRows  = reports.map(r => this.mapReport(r));
        const kpiRows     = kpis.map(k => this.mapKpi(k));
        const packageRows = packages.map(p => this.mapPackage(p));

        const sevenDaysAgo = Date.now() - 7 * 24 * 60 * 60 * 1000;
        const reportsLast7d = reportRows.filter(r => {
          const t = new Date(r.generatedAtRaw).getTime();
          return !isNaN(t) && t >= sevenDaysAgo;
        }).length;

        const scopes: ReportScope[] = ['Production', 'Quality', 'Inventory', 'Finance'];
        const scopeBreakdown = scopes.map(scope => ({
          scope,
          count: reportRows.filter(r => r.scope === scope).length,
        }));

        this.dashboard.set({
          kpis: {
            totalReports:  reportRows.length,
            totalKpis:     kpiRows.length,
            totalPackages: packageRows.length,
            reportsLast7d,
          },
          recentReports:  [...reportRows].sort((a, b) =>
            new Date(b.generatedAtRaw).getTime() - new Date(a.generatedAtRaw).getTime()
          ).slice(0, 5),
          // topKpis sorted by attainment so highest-performing KPIs appear first
          topKpis:        [...kpiRows].sort((a, b) => b.attainmentPct - a.attainmentPct).slice(0, 4),
          recentPackages: [...packageRows].sort((a, b) =>
            new Date(b.generatedAt).getTime() - new Date(a.generatedAt).getTime()
          ).slice(0, 5),
          scopeBreakdown,
        });
        this.dashboardLoading.set(false);
      },
      error: () => {
        this.dashboardError.set('Failed to load dashboard data.');
        this.dashboardLoading.set(false);
      },
    });
  }

  // ── Reports ───────────────────────────────────────────────────────────────
  loadReports(): void {
    this.reportsLoading.set(true);
    this.reportsError.set(null);

    this.safeGet<ReportResponseDto[]>(`${this.base}/Reports`, []).subscribe({
      next: list => {
        this.reports.set(list.map(r => this.mapReport(r)));
        this.reportsLoading.set(false);
      },
      error: () => {
        this.reportsError.set('Failed to load reports.');
        this.reportsLoading.set(false);
      },
    });
  }

  generateReport(payload: GenerateReportPayload): Observable<ReportResponseDto> {
    return this.http.post<ReportResponseDto>(`${this.base}/Reports/generate`, {
      scope:     payload.scope,
      productId: payload.productId ?? null,   // fallback if null
      dateFrom:  payload.dateFrom,
      dateTo:    payload.dateTo,
    });
  }

  deleteReport(reportId: string): Observable<any> {
    return this.http.delete(`${this.base}/Reports/${reportId}`);
  }

  // ── KPIs ──────────────────────────────────────────────────────────────────
  loadKpis(): void {
    this.kpisLoading.set(true);
    this.kpisError.set(null);

    this.safeGet<KPIDto[]>(`${this.base}/KPIs`, []).subscribe({
      next: list => {
        this.kpis.set(list.map(k => this.mapKpi(k)));
        this.kpisLoading.set(false);
      },
      error: () => {
        this.kpisError.set('Failed to load KPIs.');
        this.kpisLoading.set(false);
      },
    });
  }

  createKpi(payload: KPICreatePayload): Observable<KPIDto> {
    return this.http.post<KPIDto>(`${this.base}/KPIs`, payload);
  }

  updateKpi(kpiId: string, payload: KPIUpdatePayload): Observable<any> {
    return this.http.put(`${this.base}/KPIs/${kpiId}`, payload);
  }

  // Snapshot = lightweight update that only changes currentValue (not the full KPI definition)
  snapshotKpi(kpiId: string, payload: KPISnapshotPayload): Observable<KPIDto> {
    return this.http.post<KPIDto>(`${this.base}/KPIs/${kpiId}/snapshot`, payload);
  }

  deleteKpi(kpiId: string): Observable<any> {
    return this.http.delete(`${this.base}/KPIs/${kpiId}`);
  }

  // ── Audit Packages ────────────────────────────────────────────────────────
  loadPackages(): void {
    this.packagesLoading.set(true);
    this.packagesError.set(null);

    this.safeGet<AuditPackageDto[]>(`${this.base}/AuditPackages`, []).subscribe({
      next: list => {
        this.packages.set(list.map(p => this.mapPackage(p)));
        this.packagesLoading.set(false);
      },
      error: () => {
        this.packagesError.set('Failed to load audit packages.');
        this.packagesLoading.set(false);
      },
    });
  }

  createPackage(payload: AuditPackageCreatePayload): Observable<AuditPackageDto> {
    return this.http.post<AuditPackageDto>(`${this.base}/AuditPackages`, payload);
  }

  updatePackage(packageId: string, payload: AuditPackageUpdatePayload): Observable<any> {
    return this.http.put(`${this.base}/AuditPackages/${packageId}`, payload);
  }

  deletePackage(packageId: string): Observable<any> {
    return this.http.delete(`${this.base}/AuditPackages/${packageId}`);
  }

  // ── Mappers ───────────────────────────────────────────────────────────────
  private mapReport(r: ReportResponseDto): ReportRow {
    // Try to parse both JSON blobs; silently ignore malformed JSON
    let parsedMetrics: any;
    let parsedParams: any;
    try { parsedMetrics = r.metricsJSON ? JSON.parse(r.metricsJSON) : undefined; } catch { /* ignore */ }
    try { parsedParams  = r.parametersJSON ? JSON.parse(r.parametersJSON) : undefined; } catch { /* ignore */ }

    return {
      reportID:        r.reportID,
      reportIDShort:   this.shortId(r.reportID),
      scope:           r.scope,
      generatedByName: r.generatedByName || 'Unknown',
      generatedAtRaw:  r.generatedAt,
      generatedAtFmt:  this.fmtDateTime(r.generatedAt),
      generatedAgo:    this.timeAgo(r.generatedAt),
      reportURI:       r.reportURI ?? '',     // fallback if null
      parametersJSON:  r.parametersJSON ?? '{}',
      metricsJSON:     r.metricsJSON ?? '{}',
      parsedMetrics,
      parsedParams,
    };
  }

  private mapKpi(k: KPIDto): KPIRow {
    // Backend may serialise as kPIID (camel of KPIID) or kpiID — accept both.
    const id = (k as any).kPIID ?? (k as any).kpiID ?? (k as any).kPIId ?? (k as any).kpiid ?? '';
    const target  = Number(k.targetValue ?? 0);
    const current = Number(k.currentValue ?? 0);
    const pct = target > 0 ? Math.round((current / target) * 100) : 0;

    // On Target = 90–99%, Above Target = 100%+, Below Target = < 90%
    let status: KPIRow['status'] = 'Not Set';
    if (target > 0) {
      if (pct >= 100) status = 'Above Target';
      else if (pct >= 90) status = 'On Target';
      else status = 'Below Target';
    }

    return {
      kpiID:           id,
      kpiIDShort:      this.shortId(id),
      name:            k.name ?? '—',           // fallback if null
      definition:      k.definition ?? '',
      targetValue:     target,
      currentValue:    current,
      attainmentPct:   pct,
      status,
      reportingPeriod: k.reportingPeriod ?? '—',
      lastUpdatedAt:   this.fmtDateTime(k.lastUpdatedAt),
      lastUpdatedAgo:  this.timeAgo(k.lastUpdatedAt),
    };
  }

  private mapPackage(p: AuditPackageDto): AuditPackageRow {
    return {
      packageID:      p.packageID,
      packageIDShort: this.shortId(p.packageID),
      periodStart:    this.fmtDate(p.periodStart),
      periodEnd:      this.fmtDate(p.periodEnd),
      periodStartRaw: p.periodStart?.slice(0, 10) ?? '',  // safe navigation if null
      periodEndRaw:   p.periodEnd?.slice(0, 10) ?? '',
      periodLabel:    `${this.fmtDate(p.periodStart)} → ${this.fmtDate(p.periodEnd)}`,
      generatedAt:    this.fmtDateTime(p.generatedAt),
      generatedAgo:   this.timeAgo(p.generatedAt),
      packageURI:     p.packageURI ?? '',
      contentsJSON:   p.contentsJSON ?? '{}',
    };
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  // Returns last 6 hex chars of UUID for compact display
  private shortId(guid: string): string {
    if (!guid) return '—';
    return guid.replace(/-/g, '').slice(-6).toUpperCase();
  }

  private fmtDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  private fmtDateTime(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleString('en-US', { month: 'short', day: 'numeric', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  // Returns human-readable elapsed time (e.g. "3h ago")
  private timeAgo(iso: string): string {
    if (!iso) return '—';
    const diff = Date.now() - new Date(iso).getTime();
    if (isNaN(diff) || diff < 0) return '—';
    const mins  = Math.floor(diff / 60000);
    const hours = Math.floor(mins / 60);
    const days  = Math.floor(hours / 24);
    if (days  > 0) return `${days}d ago`;
    if (hours > 0) return `${hours}h ago`;
    if (mins  > 0) return `${mins}m ago`;
    return 'just now';
  }

  // Returns fallback on any HTTP error and logs the status for debugging
  private safeGet<T>(url: string, fallback: T): Observable<T> {
    return this.http.get<T>(url).pipe(
      catchError(err => {
        console.warn(`[ReportingService] GET ${url} → ${err.status}`);
        return of(fallback);
      }),
    );
  }
}
