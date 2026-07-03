import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/auth/auth.service';
import {
  ReportingService, KPIRow, KPICreatePayload, KPISnapshotPayload,
} from '../reporting.service';
import { Pill, PillVariant } from '../../../shared/components/pill/pill';
import { TranslocoModule } from '@jsverse/transloco';
import {
  TablerIconComponent,
  IconPlus, IconDownload, IconRefresh, IconEdit, IconTrash,
  IconAlertCircle, IconX, IconCheck, IconChartLine, IconBolt,
} from '@tabler/icons-angular';

type StatusFilter = 'All' | 'Above Target' | 'On Target' | 'Below Target' | 'Not Set';
// 'snapshot' mode updates only currentValue; create/edit update the full KPI definition
type ModalMode = 'create' | 'edit' | 'snapshot';

@Component({
  selector:    'app-kpis-page',
  standalone:  true,
  templateUrl: './kpis-page.html',
  styleUrl:    './kpis-page.scss',
  imports:     [CommonModule, FormsModule, TablerIconComponent, Pill, TranslocoModule],
})
export class KpisPage implements OnInit {

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly svc  = inject(ReportingService);  // reporting data service (signals)
  readonly auth = inject(AuthService);       // current user role

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconRefresh  = IconRefresh;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconKpi      = IconChartLine;
  readonly iconSnap     = IconBolt;

  // ── Filter & search signals ───────────────────────────────────────────────
  activeFilter = signal<StatusFilter>('All');
  searchQuery  = signal('');

  filteredRows = computed(() => {
    const rows   = this.svc.kpis();
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();

    return rows
      .filter(r => filter === 'All' || r.status === filter)
      .filter(r => !q
        || r.name.toLowerCase().includes(q)
        || r.definition.toLowerCase().includes(q)
        || r.reportingPeriod.toLowerCase().includes(q));
  });

  // ── Stat signals ──────────────────────────────────────────────────────────
  totalCount      = computed(() => this.svc.kpis().length);
  onTargetCount   = computed(() => this.svc.kpis().filter(r => r.status === 'On Target' || r.status === 'Above Target').length);
  belowTargetCount = computed(() => this.svc.kpis().filter(r => r.status === 'Below Target').length);
  notSetCount     = computed(() => this.svc.kpis().filter(r => r.status === 'Not Set').length);

  // ── Modal state signals ───────────────────────────────────────────────────
  showModal     = signal(false);
  modalMode     = signal<ModalMode>('create');
  modalLoading  = signal(false);
  modalError    = signal<string | null>(null);
  editRow: KPIRow | null = null;

  // Form fields prefixed 'f' to distinguish from display signals
  fName: string = '';
  fDefinition: string = '';
  fTargetValue: number = 0;
  fCurrentValue: number = 0;
  fReportingPeriod: string = '';
  fSnapshotValue: number = 0;  // only used in 'snapshot' mode

  // ── Delete confirm state ──────────────────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: KPIRow | null = null;
  deleteLoading = signal(false);

  // Roles — backend: Create/Update Admin/Finance, Snapshot Admin/Finance/Planner, Delete Admin
  get canCreateOrEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'finance';
  }

  get canSnapshot(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'finance' || r === 'planner';
  }

  get canDelete(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin';
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.loadKpis();
  }

  setFilter(f: string): void {
    this.activeFilter.set(f as StatusFilter);
    this.searchQuery.set('');
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow = null;
    this.fName = '';
    this.fDefinition = '';
    this.fTargetValue = 0;
    this.fCurrentValue = 0;
    // Default reporting period to current quarter (e.g. "2025-Q2")
    this.fReportingPeriod = `${new Date().getFullYear()}-Q${Math.ceil((new Date().getMonth() + 1) / 3)}`;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(row: KPIRow): void {
    this.modalMode.set('edit');
    this.editRow = row;
    this.fName = row.name;
    this.fDefinition = row.definition;
    this.fTargetValue = row.targetValue;
    this.fCurrentValue = row.currentValue;
    this.fReportingPeriod = row.reportingPeriod;
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openSnapshot(row: KPIRow): void {
    this.modalMode.set('snapshot');
    this.editRow = row;
    this.fSnapshotValue = row.currentValue;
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

    if (this.modalMode() === 'snapshot') {
      if (this.fSnapshotValue < 0) {
        this.modalError.set('Snapshot value must be ≥ 0.'); return;
      }
      this.modalLoading.set(true);
      const payload: KPISnapshotPayload = { currentValue: Number(this.fSnapshotValue) };
      this.svc.snapshotKpi(this.editRow!.kpiID, payload).subscribe({
        next: () => {
          this.modalLoading.set(false);
          this.showModal.set(false);
          this.svc.loadKpis();
        },
        error: (err: any) => {
          this.modalLoading.set(false);
          this.modalError.set(err?.error?.message ?? 'Failed to snapshot KPI.'); // fallback if null
        },
      });
      return;
    }

    // create / edit validation
    if (!this.fName.trim()) { this.modalError.set('Name is required.'); return; }
    if (!this.fDefinition.trim()) { this.modalError.set('Definition is required.'); return; }
    if (!this.fReportingPeriod.trim()) { this.modalError.set('Reporting period is required.'); return; }
    if (this.fTargetValue < 0) { this.modalError.set('Target value must be ≥ 0.'); return; }
    if (this.fCurrentValue < 0) { this.modalError.set('Current value must be ≥ 0.'); return; }

    const payload: KPICreatePayload = {
      name:            this.fName.trim(),
      definition:      this.fDefinition.trim(),
      targetValue:     Number(this.fTargetValue),
      currentValue:    Number(this.fCurrentValue),
      reportingPeriod: this.fReportingPeriod.trim(),
    };

    this.modalLoading.set(true);
    const obs = this.modalMode() === 'create'
      ? this.svc.createKpi(payload)
      : this.svc.updateKpi(this.editRow!.kpiID, payload);

    obs.subscribe({
      next: () => {
        this.modalLoading.set(false);
        this.showModal.set(false);
        this.svc.loadKpis();
      },
      error: (err: any) => {
        this.modalLoading.set(false);
        this.modalError.set(err?.error?.message ?? 'Failed to save KPI.'); // fallback if null
      },
    });
  }

  // ── Delete helpers ────────────────────────────────────────────────────────
  confirmDelete(row: KPIRow): void {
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
    this.svc.deleteKpi(this.deletingRow.kpiID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadKpis();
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
    const headers = ['KPI ID', 'Name', 'Definition', 'Target', 'Current', 'Attainment %', 'Period', 'Last Updated'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        `KPI-${r.kpiIDShort}`,
        `"${r.name}"`,
        `"${(r.definition ?? '').replace(/"/g, '""')}"`,
        r.targetValue,
        r.currentValue,
        r.attainmentPct,
        r.reportingPeriod,
        r.lastUpdatedAt,
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `kpis-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  statusVariant(s: KPIRow['status']): PillVariant {
    if (s === 'Above Target') return 'success';
    if (s === 'On Target')    return 'success';
    if (s === 'Below Target') return 'warning';
    return 'info';
  }

  // Returns a colour code for the attainment progress bar based on KPI health
  attainmentColor(pct: number, status: KPIRow['status']): string {
    if (status === 'Not Set') return '#94A3B8';
    if (pct >= 100) return '#6EE7B7';
    if (pct >= 90)  return '#A5B4FC';
    if (pct >= 70)  return '#FBBF24';
    return '#FCA5A5';
  }

  modalTitle(): string {
    const m = this.modalMode();
    if (m === 'create') return 'New KPI';
    if (m === 'edit')   return 'Edit KPI';
    return 'Snapshot Current Value';
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('kpi-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }
}
