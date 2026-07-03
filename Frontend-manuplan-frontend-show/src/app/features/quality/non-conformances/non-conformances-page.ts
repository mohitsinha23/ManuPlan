import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { QualityService, NCRow, CreateNCPayload } from '../quality.service';
import { WorkExecutionService, WorkOrderRow } from '../../../core/services/work-execution.service';
import { AuthService }  from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch, IconAlertOctagon, IconPlus, IconX,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// Local form shape for raising a new NCR
interface NcForm {
  relatedWOID:  string;
  description:  string;
  severity:     string;
}

@Component({
  selector:    'app-non-conformances-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './non-conformances-page.html',
  styleUrl:    './non-conformances-page.scss',
})
export class NonConformancesPage implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly svc        = inject(QualityService);         // quality data API
  private readonly weSvc      = inject(WorkExecutionService);   // work order lookup
  private readonly auth       = inject(AuthService);            // current user role
  private readonly toast      = inject(ToastService);           // in-app notification toasts
  private readonly destroyRef = inject(DestroyRef);             // used to cancel subscriptions on destroy

  readonly workOrders = signal<WorkOrderRow[]>([]);

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    nc:      IconAlertOctagon,
    plus:    IconPlus,
    close:   IconX,
  };

  // NCR severity levels — Critical requires immediate escalation
  readonly severities = ['Critical', 'Major', 'Minor'];

  // ── State signals ─────────────────────────────────────────────────────────
  readonly allRows      = signal<NCRow[]>([]);
  readonly isLoading    = signal(true);
  readonly errorMsg     = signal('');
  readonly search       = signal('');
  readonly sevFilter    = signal<string>('All');
  readonly statusFilter = signal<string>('All');
  // Tracks NCR IDs currently being closed to prevent double-clicks
  readonly closingIds   = signal<string[]>([]);

  // ── Modal state signals ───────────────────────────────────────────────────
  readonly showCreate = signal(false);
  readonly isSaving   = signal(false);
  readonly formError  = signal('');

  readonly form = signal<NcForm>({
    relatedWOID: '',
    description: '',
    severity:    'Major',
  });

  // ── Access control ────────────────────────────────────────────────────────
  readonly canCreate = computed(() => {
    const r = this.auth.user()?.role ?? '';  // safe navigation if null
    return ['Admin', 'Quality', 'Supervisor', 'Inspector'].includes(r);
  });

  // ── Computed ──────────────────────────────────────────────────────────────
  readonly filtered = computed<NCRow[]>(() => {
    const q  = this.search().toLowerCase().trim();
    const sv = this.sevFilter();
    const st = this.statusFilter();
    return this.allRows().filter(row => {
      if (sv !== 'All' && row.severity.toLowerCase() !== sv.toLowerCase()) return false;
      if (st !== 'All' && row.status.toLowerCase() !== st.toLowerCase())   return false;
      if (q && !`${row.shortId} ${row.shortWoid} ${row.description}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  // Quick count of open Critical NCRs — shown as an urgent warning badge
  readonly openCritical = computed(() =>
    this.allRows().filter(r =>
      r.severity.toLowerCase() === 'critical' &&
      (r.status.toLowerCase() === 'open' || r.status.toLowerCase() === 'underreview')
    ).length
  );

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    this.weSvc.getWorkOrders().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: rows => this.workOrders.set(rows) });
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getNCs().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => { this.allRows.set(rows); this.isLoading.set(false); },
      error: () => {
        this.errorMsg.set('Failed to load non-conformances. Check if the Quality service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Create NC ─────────────────────────────────────────────────────────────
  openCreate(): void {
    this.form.set({ relatedWOID: '', description: '', severity: 'Major' });
    this.formError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isSaving()) return;
    this.showCreate.set(false);
  }

  submitCreate(): void {
    const f = this.form();
    if (!f.relatedWOID.trim()) { this.formError.set('Work Order ID is required.'); return; }
    if (!f.description.trim()) { this.formError.set('Description is required.'); return; }

    this.isSaving.set(true);
    this.formError.set('');

    // cAPAJSON = Corrective and Preventive Action — empty on creation, filled later
    const payload: CreateNCPayload = {
      relatedWOID:  f.relatedWOID.trim(),
      detectedAt:   new Date().toISOString(),
      detectedByFK: this.auth.user()?.userId ?? crypto.randomUUID(), // safe navigation if null
      description:  f.description.trim(),
      severity:     f.severity,
      cAPAJSON:     '{}',
      status:       'Open',
    };

    this.svc.createNC(payload).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success('Non-conformance raised successfully.');
        this.isSaving.set(false);
        this.showCreate.set(false);
        this.fetch();
      },
      error: (err) => {
        this.formError.set(err?.error?.message ?? 'Failed to raise non-conformance.'); // safe navigation if null
        this.isSaving.set(false);
      },
    });
  }

  // ── Close NC ──────────────────────────────────────────────────────────────
  isClosing(ncID: string): boolean { return this.closingIds().includes(ncID); }

  canClose(row: NCRow): boolean {
    const s = row.status.toLowerCase();
    return this.canCreate() && (s === 'open' || s === 'underreview' || s === 'resolved');
  }

  // ── Close NC modal ────────────────────────────────────────────────────────
  readonly showCloseModal     = signal(false);
  readonly selectedDisposition = signal('Rework');
  closeRow: NCRow | null = null;

  // Disposition describes what happens to the non-conforming material
  readonly dispositions = [
    { value: 'Rework',           label: 'Rework — fix the defect' },
    { value: 'Scrap',            label: 'Scrap — discard the item' },
    { value: 'UseAsIs',          label: 'Use As-Is — accept with deviation' },
    { value: 'ReturnToSupplier', label: 'Return to Supplier' },
  ];

  openCloseModal(row: NCRow): void {
    this.closeRow = row;
    this.selectedDisposition.set('Rework');
    this.showCloseModal.set(true);
  }

  cancelCloseModal(): void {
    this.showCloseModal.set(false);
    this.closeRow = null;
  }

  confirmCloseNC(): void {
    if (!this.closeRow || this.isClosing(this.closeRow.ncID)) return;
    const row = this.closeRow;
    this.closingIds.update(ids => [...ids, row.ncID]);
    this.showCloseModal.set(false);

    this.svc.closeNC(row, this.selectedDisposition()).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`NC ${row.shortId} closed.`);
        this.closingIds.update(ids => ids.filter(i => i !== row.ncID));
        this.closeRow = null;
        this.fetch();
      },
      error: () => {
        this.toast.error(`Failed to close ${row.shortId}.`);
        this.closingIds.update(ids => ids.filter(i => i !== row.ncID));
      },
    });
  }

  closeNC(row: NCRow): void {
    this.openCloseModal(row);
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  severityClass(variant: string): string { return `sev-${variant}`; }

  // Merges a partial update into the form signal without losing other fields
  patchForm(patch: Partial<NcForm>): void {
    this.form.update(f => ({ ...f, ...patch }));
  }

  trackByNC(_: number, row: NCRow): string { return row.ncID; }
}
