import { Component, OnInit, inject, signal, computed, ElementRef, HostListener } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/auth/auth.service';
import {
  ReportingService, ReportRow, ReportScope, GenerateReportPayload,
} from '../reporting.service';
import { ProductsService, ProductRow } from '../../planner/products/products.service';
import { Pill, PillVariant } from '../../../shared/components/pill/pill';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconRefresh, IconTrash,
  IconChevronDown, IconChevronRight, IconReportAnalytics,
  IconAlertCircle, IconX, IconCheck, IconSearch, IconBox,
} from '@tabler/icons-angular';

type ScopeFilter = 'All' | ReportScope;

@Component({
  selector:    'app-reports-page',
  standalone:  true,
  templateUrl: './reports-page.html',
  styleUrl:    './reports-page.scss',
  imports:     [CommonModule, FormsModule, TablerIconComponent, Pill, TranslocoModule],
})
export class ReportsPage implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc      = inject(ReportingService);  // reporting data service (signals)
  readonly auth     = inject(AuthService);       // current user role
  readonly products = inject(ProductsService);   // product list for the generate-report picker
  private  readonly el = inject(ElementRef);     // DOM root reference for outside-click detection

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconRefresh  = IconRefresh;
  readonly iconTrash    = IconTrash;
  readonly iconChevDown = IconChevronDown;
  readonly iconChevRight = IconChevronRight;
  readonly iconGenerate = IconReportAnalytics;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconSearch   = IconSearch;
  readonly iconBox      = IconBox;

  // ── Filter & search signals ───────────────────────────────────────────────
  activeFilter = signal<ScopeFilter>('All');
  searchQuery  = signal('');

  readonly scopes: ReportScope[] = ['Production', 'Quality', 'Inventory', 'Finance'];

  filteredRows = computed(() => {
    const rows   = this.svc.reports();
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();

    return rows
      .filter(r => filter === 'All' || r.scope === filter)
      .filter(r => !q
        || r.reportIDShort.toLowerCase().includes(q)
        || r.generatedByName.toLowerCase().includes(q)
        || r.scope.toLowerCase().includes(q));
  });

  // ── Stat signals ──────────────────────────────────────────────────────────
  totalCount      = computed(() => this.svc.reports().length);
  productionCount = computed(() => this.svc.reports().filter(r => r.scope === 'Production').length);
  qualityCount    = computed(() => this.svc.reports().filter(r => r.scope === 'Quality').length);
  inventoryCount  = computed(() => this.svc.reports().filter(r => r.scope === 'Inventory').length);
  financeCount    = computed(() => this.svc.reports().filter(r => r.scope === 'Finance').length);

  // Expansion — plain Set used here (not a signal) because it drives only template re-render
  expandedIds = new Set<string>();
  toggleRow(id: string): void {
    this.expandedIds.has(id) ? this.expandedIds.delete(id) : this.expandedIds.add(id);
  }
  isExpanded(id: string): boolean { return this.expandedIds.has(id); }

  // ── Generate modal state ──────────────────────────────────────────────────
  showModal     = signal(false);
  modalLoading  = signal(false);
  modalError    = signal<string | null>(null);

  // Form fields prefixed 'f' to distinguish from display signals
  fScope:     ReportScope = 'Production';
  fProductId: string = '';
  fDateFrom:  string = '';
  fDateTo:    string = '';

  // Product picker state (custom searchable dropdown)
  readonly productPickerOpen = signal(false);
  readonly productSearch     = signal('');
  readonly selectedProductLabel = signal<string>('');

  readonly filteredProducts = computed<ProductRow[]>(() => {
    const all = this.products.data()?.rows ?? [];  // safe navigation if null
    const q   = this.productSearch().toLowerCase().trim();
    if (!q) return all;
    return all.filter(p =>
      p.title.toLowerCase().includes(q) ||
      p.sku.toLowerCase().includes(q) ||
      p.idShort.toLowerCase().includes(q),
    );
  });

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: ReportRow | null = null;
  deleteLoading = signal(false);

  // Role checks — backend allows Admin/Finance/Planner/Quality/Auditor to generate
  get canGenerate(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase();
    return ['admin', 'finance', 'planner', 'quality', 'auditor'].includes(r);
  }

  get canDelete(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin';
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadReports();
  }

  setFilter(f: string): void {
    this.activeFilter.set(f as ScopeFilter);
    this.searchQuery.set('');
  }

  // ── Generate modal ────────────────────────────────────────────────────────
  openGenerate(): void {
    const today = new Date();
    const monthAgo = new Date(today);
    monthAgo.setDate(today.getDate() - 30);

    this.fScope     = 'Production';
    this.fProductId = '';
    this.fDateFrom  = monthAgo.toISOString().slice(0, 10);
    this.fDateTo    = today.toISOString().slice(0, 10);
    this.selectedProductLabel.set('');
    this.productSearch.set('');
    this.productPickerOpen.set(false);
    this.modalError.set(null);
    this.showModal.set(true);

    // Load products list once so the picker has data. Service caches in signal.
    if (!this.products.data()) {
      this.products.loadPage();
    }
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.productPickerOpen.set(false);
  }

  // ── Product picker ────────────────────────────────────────────────────────
  toggleProductPicker(e: Event): void {
    e.stopPropagation();
    this.productPickerOpen.update(v => !v);
    if (this.productPickerOpen()) this.productSearch.set('');
  }

  selectProduct(p: ProductRow, e: Event): void {
    e.stopPropagation();
    this.fProductId = p.productID;
    this.selectedProductLabel.set(`${p.title} · ${p.sku}`);
    this.productPickerOpen.set(false);
    this.productSearch.set('');
  }

  clearProductSelection(e: Event): void {
    e.stopPropagation();
    this.fProductId = '';
    this.selectedProductLabel.set('');
    this.productSearch.set('');
  }

  // Close the product picker when clicking outside it
  @HostListener('document:click', ['$event.target'])
  onDocClick(target: EventTarget | null): void {
    if (!this.productPickerOpen()) return;
    const root = this.el.nativeElement.querySelector('.rep-product-picker');
    if (root && target instanceof Node && !root.contains(target)) {
      this.productPickerOpen.set(false);
    }
  }

  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fScope) { this.modalError.set('Scope is required.'); return; }
    if (!this.fDateFrom || !this.fDateTo) { this.modalError.set('Date range is required.'); return; }
    if (this.fDateTo < this.fDateFrom) { this.modalError.set('Date To must be on or after Date From.'); return; }

    const payload: GenerateReportPayload = {
      scope:    this.fScope,
      productId: this.fProductId.trim() || undefined,
      dateFrom: this.fDateFrom,
      dateTo:   this.fDateTo,
    };

    this.modalLoading.set(true);
    this.svc.generateReport(payload).subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadReports();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? err?.message ?? 'Failed to generate report.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: ReportRow): void {
    this.deletingRow = row;
    this.showDeleteConfirm.set(true);
  }

  cancelDelete(): void {
    this.deletingRow = null;
    this.showDeleteConfirm.set(false);
  }

  doDelete(): void {
    if (!this.deletingRow) return;
    this.deleteLoading.set(true);
    this.svc.deleteReport(this.deletingRow.reportID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadReports();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  // ── Export ────────────────────────────────────────────────────────────────
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['Report ID', 'Scope', 'Generated By', 'Generated At'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        `RPT-${r.reportIDShort}`,
        r.scope,
        `"${r.generatedByName}"`,
        r.generatedAtFmt,
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `reports-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  // ── Template helpers ──────────────────────────────────────────────────────
  scopeVariant(scope: string): PillVariant {
    const v = (scope ?? '').toLowerCase();
    if (v === 'production') return 'info';
    if (v === 'quality')    return 'success';
    if (v === 'inventory')  return 'warning';
    if (v === 'finance')    return 'danger';
    return 'info';
  }

  formatMetricsPreview(row: ReportRow): string {
    if (!row.parsedMetrics) return row.metricsJSON;
    try { return JSON.stringify(row.parsedMetrics, null, 2); }
    catch { return row.metricsJSON; }
  }

  hasWarnings(row: ReportRow): boolean {
    return Array.isArray(row.parsedMetrics?.Warnings) && row.parsedMetrics.Warnings.length > 0; // safe navigation if null
  }

  // ── Pretty rendering for the expanded detail row ──────────────────────────
  // The backend stores parameters/metrics as opaque JSON strings (shape varies
  // per scope). The mapper already parses them; here we shape them into the
  // label/value rows the template uses, with Percent / date / ratio formatting.

  private humanizeKey(key: string): string {
    if (!key) return '';
    return key
      .replace(/([A-Z])([A-Z][a-z])/g, '$1 $2')
      .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
      .trim();
  }

  private formatValue(key: string, val: any): string {
    if (val === null || val === undefined || val === '') return '—';
    if (typeof val === 'boolean') return val ? 'Yes' : 'No';

    if (typeof val === 'string') {
      if (/^\d{4}-\d{2}-\d{2}/.test(val)) {
        const d = new Date(val);
        if (!isNaN(d.getTime())) {
          const hasTime = val.includes('T') && !/T00:00:00/.test(val);
          return hasTime
            ? d.toLocaleString('en-US', { month: 'short', day: 'numeric', year: 'numeric', hour: '2-digit', minute: '2-digit' })
            : d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
        }
      }
      return val;
    }

    if (typeof val === 'number') {
      // Keys ending in Percent, Pct, or Rate are formatted as percentages
      if (/Percent$/i.test(key) || /Pct$/i.test(key) || /Rate$/i.test(key)) {
        return `${Number(val).toFixed(val % 1 === 0 ? 0 : 1)}%`;
      }
      return val.toLocaleString();
    }

    if (typeof val === 'object' && val !== null) {
      try { return JSON.stringify(val); } catch { return '—'; }
    }

    return String(val);
  }

  paramRows(row: ReportRow): { label: string; value: string }[] {
    const p = row.parsedParams;
    if (!p || typeof p !== 'object' || Array.isArray(p)) return [];
    return Object.entries(p).map(([k, v]) => ({
      label: this.humanizeKey(k),
      value: this.formatValue(k, v),
    }));
  }

  // Groups metric fields into sections (nested objects become sections; flat fields go into Summary)
  metricSections(row: ReportRow): { name: string; rows: { label: string; value: string; accent: 'percent' | 'count' | 'plain' }[] }[] {
    const m = row.parsedMetrics;
    if (!m || typeof m !== 'object' || Array.isArray(m)) return [];

    const sections: { name: string; rows: { label: string; value: string; accent: 'percent' | 'count' | 'plain' }[] }[] = [];
    const flatRows: { label: string; value: string; accent: 'percent' | 'count' | 'plain' }[] = [];

    for (const [key, val] of Object.entries(m)) {
      if (key === 'Warnings') continue;
      if (val && typeof val === 'object' && !Array.isArray(val)) {
        sections.push({
          name: this.humanizeKey(key),
          rows: Object.entries(val as object).map(([k, v]) => ({
            label: this.humanizeKey(k),
            value: this.formatValue(k, v),
            accent: this.accentFor(k, v),
          })),
        });
      } else if (!Array.isArray(val)) {
        flatRows.push({
          label: this.humanizeKey(key),
          value: this.formatValue(key, val),
          accent: this.accentFor(key, val),
        });
      }
    }

    if (flatRows.length) sections.unshift({ name: 'Summary', rows: flatRows });
    return sections;
  }

  private accentFor(key: string, val: any): 'percent' | 'count' | 'plain' {
    if (/Percent$|Pct$|Rate$/i.test(key)) return 'percent';
    if (typeof val === 'number' && val >= 100) return 'count';
    return 'plain';
  }

  metricWarnings(row: ReportRow): string[] {
    const w = row.parsedMetrics?.Warnings;  // safe navigation if null
    return Array.isArray(w) ? w.map(String) : [];
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('rep-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }
}
