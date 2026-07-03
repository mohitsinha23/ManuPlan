import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, catchError, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { QUALITY_PASS_THRESHOLD, DEFAULT_GUID } from '../../shared/constants/common.constants';

// ── Raw DTOs ───────────────────────────────────────────────────────

export interface InspectionPlanDto {
  planID:       string;
  productID:    string;
  name:         string;
  description:  string | null;
  sampleSize:   number;
  passThreshold: number;  // percentage e.g. 95
  status:       string;   // "Active" | "Inactive"
  createdAt:    string;
}

export interface InspectionResultDto {
  resultID:        string;
  planID:          string;
  woid:            string | null;
  sampleID:        string | null;
  testResultsJSON: string | null;
  inspectorFK:     string;
  inspectedAt:     string;
  verdict:         string;  // "Pass" | "Fail"
  evidenceURI:     string | null;
  status:          string;  // "Pending" | "Completed" | "UnderReview"
}

// NCR = Non-Conformance Report — raised when a product fails to meet quality standards
export interface NonConformanceDto {
  nCID:         string;          // System.Text.Json camelCase of NCID
  relatedWOID:  string;          // camelCase of RelatedWOID
  detectedAt:   string;
  detectedByFK: string;
  description:  string;
  severity:     string;          // "Critical" | "Major" | "Minor"
  disposition:  string | null;
  capaJSON:     string;
  status:       string;          // "Open" | "UnderReview" | "Resolved" | "Closed"
}

// ── View models ───────────────────────────────────────────────────

export interface PlanRow {
  planID:        string;
  shortId:       string;
  productID:     string;
  shortPid:      string;
  name:          string;
  description:   string;
  sampleSize:    number;
  passThreshold: number;
  status:        string;
  statusVariant: 'success' | 'danger' | 'info';
  createdAt:     string;
}

export interface ResultRow {
  resultID:      string;
  shortId:       string;
  planID:        string;
  shortPlanId:   string;
  woid:          string;
  shortWoid:     string;
  inspectedQty:  number;
  passedQty:     number;
  failedQty:     number;
  // yieldPct = passedQty / inspectedQty * 100 — key quality metric
  yieldPct:      number;
  verdict:       string;
  verdictVariant: 'success' | 'danger' | 'warning';
  inspectedAt:   string;
  relativeTime:  string;
  notes:         string;
}

export interface NCRow {
  ncID:            string;
  shortId:         string;
  relatedWOID:     string;
  shortWoid:       string;
  description:     string;
  severity:        string;
  severityVariant: 'danger' | 'warning' | 'info';
  status:          string;
  statusVariant:   'success' | 'danger' | 'warning' | 'info';
  detectedByFK:    string;
  raisedAt:        string;
  rawDetectedAt:   string;
}

export interface CreateNCPayload {
  relatedWOID:  string;
  detectedAt:   string;
  detectedByFK: string;
  description:  string;
  severity:     string;
  disposition?: string;
  cAPAJSON:     string;
  status:       string;
}

export interface QualityKpis {
  totalPlans:     number;
  activePlans:    number;
  totalResults:   number;
  passCount:      number;
  failCount:      number;
  openNCs:        number;
  criticalNCs:    number;
  avgYield:       number;
}

export interface CreatePlanDto {
  productID:     string;
  stage:         string;   // 'Incoming' | 'InProcess' | 'Final'
  name:          string;
  description?:  string;
  sampleSize:    number;
  passThreshold: number;
  createdByFK?:  string;
}

export interface CreateResultDto {
  planID:        string;
  woid?:         string;
  sampleID?:     string;
  inspectorFK:   string;
  inspectedQty:  number;
  passedQty:     number;
  failedQty:     number;
  notes?:        string;
}

// ── Service ───────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class QualityService {
  private readonly http = inject(HttpClient);    // HTTP client for API calls
  private readonly api  = environment.api.quality; // quality microservice base URL

  // ── Inspection Plans ──────────────────────────────────────────────────────

  getPlans(): Observable<PlanRow[]> {
    return this.http.get<any>(`${this.api}/InspectionPlan`).pipe(
      map(res => {
        const raw: InspectionPlanDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(p => this.mapPlan(p));
      }),
      catchError(err => {
        console.warn('[QualityService] InspectionPlan/GetAll →', err.status);
        return of([]);
      })
    );
  }

  // Backend stores plan metadata inside SamplingRuleJSON — this wraps it before posting
  createPlan(dto: CreatePlanDto): Observable<any> {
    const payload = {
      ProductID:        dto.productID,
      Stage:            dto.stage ?? 'Incoming',
      SamplingRuleJSON: JSON.stringify({
        name:          dto.name,
        description:   dto.description ?? '',
        sampleSize:    dto.sampleSize,
        passThreshold: dto.passThreshold,
      }),
      TestsJSON:    '{}',
      CreatedByFK:  dto.createdByFK ?? DEFAULT_GUID,
      Status:       'Active',
    };
    return this.http.post(`${this.api}/InspectionPlan`, payload);
  }

  // ── Inspection Results ────────────────────────────────────────────────────

  getResults(): Observable<ResultRow[]> {
    return this.http.get<any>(`${this.api}/InspectionResult`).pipe(
      map(res => {
        const raw: InspectionResultDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(r => this.mapResult(r));
      }),
      catchError(err => {
        console.warn('[QualityService] InspectionResult/GetAll →', err.status);
        return of([]);
      })
    );
  }

  // QUALITY_PASS_THRESHOLD = e.g. 0.95 — auto-computes Pass/Fail verdict server-side
  createResult(dto: CreateResultDto): Observable<any> {
    const testResultsJSON = JSON.stringify({
      inspectedQty: dto.inspectedQty,
      passedQty:    dto.passedQty,
      failedQty:    dto.failedQty,
      notes:        dto.notes ?? '',
    });
    const verdict = dto.passedQty >= dto.inspectedQty * QUALITY_PASS_THRESHOLD ? 'Pass' : 'Fail';
    const payload = {
      planID:          dto.planID,
      woid:            dto.woid ?? null,    // fallback if null
      sampleID:        dto.sampleID ?? crypto.randomUUID(),
      inspectorFK:     dto.inspectorFK,
      inspectedAt:     new Date().toISOString(),
      verdict,
      testResultsJSON,
      status:          'Completed',
    };
    return this.http.post(`${this.api}/InspectionResult`, payload);
  }

  // ── Non-Conformances ──────────────────────────────────────────────────────

  createNC(payload: CreateNCPayload): Observable<any> {
    return this.http.post(`${this.api}/NonConformance`, payload);
  }

  // Closing an NC requires sending all existing fields plus the updated Status and Disposition
  closeNC(row: NCRow, disposition: string): Observable<any> {
    const dto = {
      RelatedWOID:  row.relatedWOID || DEFAULT_GUID,
      DetectedAt:   row.rawDetectedAt || new Date().toISOString(),
      DetectedByFK: row.detectedByFK || DEFAULT_GUID,
      Description:  row.description  || '',
      Severity:     row.severity     || 'Minor',
      Disposition:  disposition,
      CAPAJSON:     '',
      Status:       'Closed',
    };
    return this.http.put(`${this.api}/NonConformance/${row.ncID}`, dto);
  }

  getNCs(): Observable<NCRow[]> {
    return this.http.get<any>(`${this.api}/NonConformance`).pipe(
      map(res => {
        const raw: NonConformanceDto[] = Array.isArray(res) ? res : (res?.data ?? res?.Data ?? []); // safe navigation if null
        return raw.map(n => this.mapNC(n));
      }),
      catchError(err => {
        console.warn('[QualityService] NonConformance/GetAll →', err.status);
        return of([]);
      })
    );
  }

  // ── KPI aggregation ───────────────────────────────────────────────────────

  buildKpis(plans: PlanRow[], results: ResultRow[], ncs: NCRow[]): QualityKpis {
    const passCount = results.filter(r => r.verdict === 'Pass').length;
    const failCount = results.filter(r => r.verdict === 'Fail').length;
    const yields    = results.map(r => r.yieldPct).filter(y => y > 0);
    const avgYield  = yields.length > 0
      ? Math.round(yields.reduce((a, b) => a + b, 0) / yields.length)
      : 0;

    return {
      totalPlans:   plans.length,
      activePlans:  plans.filter(p => p.status.toLowerCase() === 'active').length,
      totalResults: results.length,
      passCount,
      failCount,
      // openNCs includes both 'Open' and 'UnderReview' — both need attention
      openNCs:      ncs.filter(n => n.status.toLowerCase() === 'open' || n.status.toLowerCase() === 'underreview').length,
      criticalNCs:  ncs.filter(n => n.severity.toLowerCase() === 'critical').length,
      avgYield,
    };
  }

  // ── Mapping ───────────────────────────────────────────────────────────────

  private mapPlan(p: any): PlanRow {
    const planID    = p.planID    ?? p.PlanID    ?? '';
    const productID = p.productID ?? p.ProductID ?? '';
    const stage     = p.stage     ?? p.Stage     ?? '';
    const rawStatus = p.status    ?? p.Status    ?? '';
    const statusLabels = ['Active', 'Superseded', 'Draft'];
    const status = typeof rawStatus === 'number'
      ? (statusLabels[rawStatus] ?? 'Unknown')
      : String(rawStatus);

    // name / sampleSize / passThreshold are stored inside SamplingRuleJSON
    const samplingJSON = p.samplingRuleJSON ?? p.SamplingRuleJSON ?? '';
    let name = '', description = '—', sampleSize = 0, passThreshold = 0;
    if (samplingJSON) {
      try {
        const parsed = JSON.parse(samplingJSON);
        name          = parsed.name          ?? parsed.Name          ?? '';
        description   = parsed.description   ?? parsed.Description   ?? '—';
        sampleSize    = parsed.sampleSize    ?? parsed.SampleSize    ?? 0;
        passThreshold = parsed.passThreshold ?? parsed.PassThreshold ?? 0;
      } catch { /* malformed JSON */ }
    }
    // Fallback: show Stage value as name for legacy records with empty SamplingRuleJSON
    if (!name) name = String(stage) || `Plan ${planID.slice(-6).toUpperCase()}`;

    return {
      planID,
      shortId:       this.shortId(planID, 'QP'),
      productID,
      shortPid:      this.shortId(productID, 'PRD'),
      name,
      description,
      sampleSize,
      passThreshold,
      status,
      statusVariant: status.toLowerCase() === 'active' ? 'success' : 'danger',
      createdAt:     '—',
    };
  }

  private mapResult(r: any): ResultRow {
    const resultID   = r.resultID   ?? r.ResultID   ?? '';
    const planID     = r.planID     ?? r.PlanID     ?? '';
    const woid       = r.woid       ?? r.WOID       ?? r.Woid ?? null;
    const verdict    = r.verdict    ?? r.Verdict    ?? '';
    const inspectedAt = r.inspectedAt ?? r.InspectedAt ?? '';
    const jsonStr    = r.testResultsJSON ?? r.TestResultsJSON ?? null;

    // inspectedQty / passedQty / failedQty are stored as JSON; extract them here
    let inspectedQty = 0, passedQty = 0, failedQty = 0, notes = '—';
    if (jsonStr) {
      try {
        const parsed = JSON.parse(jsonStr);
        inspectedQty = parsed.inspectedQty ?? parsed.InspectedQty ?? 0;
        passedQty    = parsed.passedQty    ?? parsed.PassedQty    ?? 0;
        failedQty    = parsed.failedQty    ?? parsed.FailedQty    ?? 0;
        notes        = parsed.notes        ?? parsed.Notes        ?? '—';
      } catch { /* malformed JSON */ }
    }
    const total    = inspectedQty > 0 ? inspectedQty : 1;
    const yieldPct = Math.round((passedQty / total) * 100);
    const v        = verdict.toLowerCase();
    return {
      resultID,
      shortId:        this.shortId(resultID, 'QR'),
      planID,
      shortPlanId:    this.shortId(planID, 'QP'),
      woid:           woid ?? '',    // fallback if null
      shortWoid:      woid ? this.shortId(woid, 'WO') : '—',
      inspectedQty,
      passedQty,
      failedQty,
      yieldPct,
      verdict,
      verdictVariant: v === 'pass' ? 'success' : v === 'fail' ? 'danger' : 'warning',
      inspectedAt:    this.formatDate(inspectedAt),
      relativeTime:   this.relativeTime(inspectedAt),
      notes,
    };
  }

  private mapNC(n: any): NCRow {
    // Dynamic key lookup handles camelCase differences (nCID vs ncID vs NCID)
    const keys       = Object.keys(n);
    const ncKey      = keys.find(k => k.toLowerCase() === 'ncid');
    const woKey      = keys.find(k => k.toLowerCase() === 'relatedwoid');
    const ncID       = ncKey ? n[ncKey] : '';
    const woID       = woKey ? n[woKey] : '';
    const severity   = n.Severity   ?? n.severity   ?? '';
    const status     = n.Status     ?? n.status     ?? '';
    const desc       = n.Description ?? n.description ?? '';
    const detectedAt = n.DetectedAt ?? n.detectedAt ?? '';
    const detectedBy = n.DetectedByFK ?? n.detectedByFK ?? '';
    const sev = severity.toLowerCase();
    const st  = status.toLowerCase();
    return {
      ncID,
      shortId:         this.shortId(ncID, 'NC'),
      relatedWOID:     woID,
      shortWoid:       woID ? this.shortId(woID, 'WO') : '—',
      description:     desc,
      severity,
      severityVariant: sev === 'critical' ? 'danger' : sev === 'major' ? 'warning' : 'info',
      status,
      statusVariant:   st === 'closed'      ? 'success'
                     : st === 'open'        ? 'danger'
                     : st === 'underreview' ? 'warning' : 'info',
      detectedByFK:    detectedBy,
      raisedAt:        this.formatDate(detectedAt),
      rawDetectedAt:   detectedAt,
    };
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  // Returns a short display ID like "QP-A1B2C3" from a full UUID
  private shortId(guid: string, prefix: string): string {
    if (!guid) return `${prefix}-—`;
    return `${prefix}-${guid.replace(/-/g, '').slice(-6).toUpperCase()}`;
  }

  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  // Returns human-readable elapsed time (e.g. "3h ago")
  private relativeTime(iso: string): string {
    try {
      const diff = Date.now() - new Date(iso).getTime();
      const mins = Math.floor(diff / 60000);
      if (mins < 1)  return 'just now';
      if (mins < 60) return `${mins}m ago`;
      const hrs = Math.floor(mins / 60);
      if (hrs < 24)  return `${hrs}h ago`;
      return `${Math.floor(hrs / 24)}d ago`;
    } catch { return '—'; }
  }
}
