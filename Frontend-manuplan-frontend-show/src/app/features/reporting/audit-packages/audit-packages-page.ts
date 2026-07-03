import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/auth/auth.service';
import {
  ReportingService, AuditPackageRow, AuditPackageCreatePayload,
} from '../reporting.service';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconRefresh, IconEdit, IconTrash,
  IconChevronDown, IconChevronRight, IconClipboardCheck,
  IconAlertCircle, IconX, IconCheck, IconExternalLink,
} from '@tabler/icons-angular';

type ModalMode = 'create' | 'edit';

// Audit package = a bundled collection of reports/data covering a specific reporting period
@Component({
  selector:    'app-audit-packages-page',
  standalone:  true,
  templateUrl: './audit-packages-page.html',
  styleUrl:    './audit-packages-page.scss',
  imports:     [CommonModule, FormsModule, TablerIconComponent, TranslocoModule],
})
export class AuditPackagesPage implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc  = inject(ReportingService);  // reporting data service (signals)
  readonly auth = inject(AuthService);       // current user role

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconRefresh  = IconRefresh;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconChevDown = IconChevronDown;
  readonly iconChevRight = IconChevronRight;
  readonly iconPkg      = IconClipboardCheck;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconLink     = IconExternalLink;

  // ── Search signal ─────────────────────────────────────────────────────────
  searchQuery = signal('');

  filteredRows = computed(() => {
    const rows = this.svc.packages();
    const q    = this.searchQuery().toLowerCase().trim();
    return rows.filter(r => !q
      || r.packageIDShort.toLowerCase().includes(q)
      || r.periodLabel.toLowerCase().includes(q)
      || (r.packageURI ?? '').toLowerCase().includes(q));  // safe navigation if null
  });

  // ── Stat signals (derived from service data) ──────────────────────────────
  totalCount = computed(() => this.svc.packages().length);
  thisYearCount = computed(() => {
    const year = new Date().getFullYear();
    return this.svc.packages().filter(r => r.periodStartRaw.startsWith(String(year))).length;
  });
  withUriCount = computed(() => this.svc.packages().filter(r => !!r.packageURI && r.packageURI.length > 0).length); // converts to boolean
  recentCount = computed(() => {
    const thirtyDaysAgo = Date.now() - 30 * 24 * 60 * 60 * 1000;
    return this.svc.packages().filter(r => {
      // Parse from generatedAt formatted string isn't reliable; skip if not parseable.
      const d = new Date(r.generatedAt);
      return !isNaN(d.getTime()) && d.getTime() >= thirtyDaysAgo;
    }).length;
  });

  // Expansion — plain Set (not signal) since it only drives template re-render
  expandedIds = new Set<string>();
  toggleRow(id: string): void {
    this.expandedIds.has(id) ? this.expandedIds.delete(id) : this.expandedIds.add(id);
  }
  isExpanded(id: string): boolean { return this.expandedIds.has(id); }

  // ── Modal state signals ───────────────────────────────────────────────────
  showModal     = signal(false);
  modalMode     = signal<ModalMode>('create');
  modalLoading  = signal(false);
  modalError    = signal<string | null>(null);
  editRow: AuditPackageRow | null = null;

  // Form fields prefixed 'f' to distinguish from display signals
  fPeriodStart: string = '';
  fPeriodEnd:   string = '';
  fContents:    string = '{}';
  fUri:         string = '';

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: AuditPackageRow | null = null;
  deleteLoading = signal(false);

  // Role checks — backend: Create/Update Admin/Auditor, Delete Admin
  get canCreateOrEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'auditor';
  }

  get canDelete(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin';
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadPackages();
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow = null;
    const today = new Date();
    const start = new Date(today);
    // Default period start to the 1st of the current month
    start.setDate(1);
    this.fPeriodStart = start.toISOString().slice(0, 10);
    this.fPeriodEnd   = today.toISOString().slice(0, 10);
    this.fContents    = '{}';
    this.fUri         = '';
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(row: AuditPackageRow): void {
    this.modalMode.set('edit');
    this.editRow = row;
    this.fPeriodStart = row.periodStartRaw;
    this.fPeriodEnd   = row.periodEndRaw;
    this.fContents    = row.contentsJSON || '{}';
    this.fUri         = row.packageURI ?? '';   // fallback if null
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fPeriodStart || !this.fPeriodEnd) {
      this.modalError.set('Period start and end are required.'); return;
    }
    if (this.fPeriodEnd < this.fPeriodStart) {
      this.modalError.set('Period end must be on or after period start.'); return;
    }

    // Validate ContentsJSON parses
    try {
      JSON.parse(this.fContents || '{}');
    } catch {
      this.modalError.set('Contents JSON is not valid JSON.'); return;
    }

    if (this.fUri && this.fUri.length > 500) {
      this.modalError.set('Package URI must be 500 characters or less.'); return;
    }

    // Pad dates to full ISO timestamps so the backend receives unambiguous values
    const payload: AuditPackageCreatePayload = {
      periodStart:  `${this.fPeriodStart}T00:00:00`,
      periodEnd:    `${this.fPeriodEnd}T23:59:59`,
      contentsJSON: this.fContents || '{}',
      packageURI:   this.fUri.trim(),
    };

    this.modalLoading.set(true);
    const obs = this.modalMode() === 'create'
      ? this.svc.createPackage(payload)
      : this.svc.updatePackage(this.editRow!.packageID, payload);

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadPackages();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? 'Failed to save audit package.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: AuditPackageRow): void {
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
    this.svc.deletePackage(this.deletingRow.packageID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadPackages();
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
    const headers = ['Package ID', 'Period Start', 'Period End', 'Generated At', 'URI'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        `PKG-${r.packageIDShort}`,
        r.periodStartRaw,
        r.periodEndRaw,
        r.generatedAt,
        r.packageURI ?? '',   // fallback if null
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `audit-packages-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  // Pretty-prints the raw contentsJSON for the expanded detail panel
  formatJson(text: string): string {
    try { return JSON.stringify(JSON.parse(text || '{}'), null, 2); }
    catch { return text; }
  }

  modalTitle(): string {
    return this.modalMode() === 'create' ? 'New Audit Package' : 'Edit Audit Package';
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('apkg-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }
}
