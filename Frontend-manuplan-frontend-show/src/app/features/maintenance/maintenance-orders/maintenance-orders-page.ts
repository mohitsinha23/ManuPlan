import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { MaintenanceService, MwoRow, CreateMwoDto, WorkCenterLite } from '../maintenance.service';
import { AuthService }  from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { DEFAULT_GUID } from '../../../shared/constants/common.constants';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch, IconPlus,
  IconPlayerPlay, IconCheck,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

interface MwoForm {
  workCenterID: string;
  isBreakdown:  boolean;
  notes:        string;
  reportedAt:   string;
}

@Component({
  selector:    'app-maintenance-orders-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './maintenance-orders-page.html',
  styleUrl:    './maintenance-orders-page.scss',
})
export class MaintenanceOrdersPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(MaintenanceService);  // MWO CRUD + status transitions
  private readonly toast      = inject(ToastService);        // show success/error toasts
  private readonly destroyRef = inject(DestroyRef);          // triggers cleanup on destroy
  readonly auth               = inject(AuthService);         // current user + role

  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    plus:    IconPlus,
    start:   IconPlayerPlay,
    done:    IconCheck,
  };

  // ── State ────────────────────────────────────────────────────
  readonly allRows      = signal<MwoRow[]>([]);            // full unfiltered MWO list
  readonly workCenters  = signal<WorkCenterLite[]>([]);    // used to resolve WC names in rows
  readonly isLoading    = signal(true);
  readonly errorMsg     = signal('');
  readonly search       = signal('');                      // text filter bound to search input
  readonly typeFilter   = signal<string>('All');           // Breakdown vs Maintenance filter
  readonly statusFilter = signal<string>('All');           // status tab selection
  // Tracks MWO IDs currently being updated to prevent double-clicks
  readonly updatingIds  = signal<string[]>([]);

  // ── Modal ─────────────────────────────────────────────────────
  readonly showCreate = signal(false);
  readonly isSaving   = signal(false);
  readonly formError  = signal('');

  readonly form = signal<MwoForm>({
    workCenterID: '',
    isBreakdown:  false,
    notes:        '',
    reportedAt:   '',
  });

  // ── Access control ────────────────────────────────────────────
  readonly canCreate = computed(() => {
    const r = this.auth.user()?.role ?? ''; // safe navigation if null / fallback if null
    return ['Admin', 'Maintenance', 'Supervisor'].includes(r);
  });

  // ── Computed ─────────────────────────────────────────────────
  // wcMap resolves workCenterID → name without a separate API call per row
  readonly wcMap = computed<Record<string, string>>(() => {
    const m: Record<string, string> = {};
    this.workCenters().forEach(wc => { m[wc.workCenterID] = wc.name; });
    return m;
  });

  // resolvedRows injects workCenterName into each row after the WC list loads
  readonly resolvedRows = computed<MwoRow[]>(() => {
    const map = this.wcMap();
    return this.allRows().map(r => ({
      ...r,
      workCenterName: map[r.workCenterID] ?? r.workCenterID, // fallback to ID if name not found
    }));
  });

  readonly filtered = computed<MwoRow[]>(() => {
    const q  = this.search().toLowerCase().trim();
    const tp = this.typeFilter();
    const st = this.statusFilter();
    return this.resolvedRows().filter(row => {
      if (tp !== 'All' && row.typeLabel.toLowerCase() !== tp.toLowerCase())   return false;
      if (st !== 'All' && row.status.toLowerCase() !== st.toLowerCase())      return false;
      if (q && !`${row.shortId} ${row.workCenterName} ${row.notes}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly openCount = computed(() =>
    this.allRows().filter(r => r.status.toLowerCase() === 'reported').length
  );

  readonly inProgressCount = computed(() =>
    this.allRows().filter(r => r.status.toLowerCase() === 'inprogress').length
  );

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void {
    this.svc.getWorkCenters().pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
      .subscribe(wcs => this.workCenters.set(wcs));
    this.fetch();
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getMWOs().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => { this.allRows.set(rows); this.isLoading.set(false); },
      error: () => {
        this.errorMsg.set('Failed to load maintenance work orders. Check if the Maintenance service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Status transitions ────────────────────────────────────────
  isUpdating(mwoID: string): boolean { return this.updatingIds().includes(mwoID); }

  // Returns the next logical action based on current status (linear workflow)
  nextAction(status: string): { label: string; newStatus: string } | null {
    const s = status.toLowerCase();
    if (s === 'reported')   return { label: 'Start',    newStatus: 'InProgress' };
    if (s === 'inprogress') return { label: 'Complete', newStatus: 'Completed'  };
    return null;
  }

  changeStatus(row: MwoRow, newStatus: string): void {
    if (this.isUpdating(row.mwoID)) return;
    this.updatingIds.update(ids => [...ids, row.mwoID]);

    const id    = Number(row.mwoID);
    const call$ = newStatus === 'InProgress'
      ? this.svc.startMWO(id, row)    // full PUT — backend needs all fields
      : this.svc.completeMWO(id);     // POST to /complete endpoint

    call$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ // auto-unsubscribe on destroy
      next: () => {
        const label = newStatus === 'InProgress' ? 'started' : 'completed';
        this.toast.success(`MWO ${row.shortId} ${label}.`);
        this.removeUpdating(row.mwoID);
        this.fetch();
      },
      error: () => {
        this.toast.error(`Failed to update ${row.shortId}.`);
        this.removeUpdating(row.mwoID);
      },
    });
  }

  private removeUpdating(id: string): void {
    this.updatingIds.update(ids => ids.filter(i => i !== id));
  }

  // ── Create modal ──────────────────────────────────────────────
  openCreate(): void {
    this.form.set({ workCenterID: '', isBreakdown: false, notes: '', reportedAt: '' });
    this.formError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isSaving()) return;
    this.showCreate.set(false);
  }

  submitCreate(): void {
    const f = this.form();
    if (!f.workCenterID) { this.formError.set('Work center is required.'); return; }

    this.isSaving.set(true);
    this.formError.set('');

    const dto: CreateMwoDto = {
      workCenterID:    f.workCenterID,
      notes:           f.notes.trim() || undefined,
      // Use provided date or fall back to now
      reportedAt:      f.reportedAt ? new Date(f.reportedAt).toISOString() : new Date().toISOString(),
      downtimeMinutes: 0,
      performedByFK:   this.auth.user()?.userId ?? DEFAULT_GUID, // safe navigation if null / fallback if null
      status:          'Reported',
    };

    this.svc.createMWO(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        const wcName = this.wcMap()[f.workCenterID] ?? f.workCenterID;
        this.toast.success(`Maintenance work order created for "${wcName}".`);
        this.isSaving.set(false);
        this.showCreate.set(false);
        this.fetch();
      },
      error: (err) => {
        this.formError.set(err?.error?.message ?? 'Failed to create maintenance work order.'); // safe navigation if null / fallback if null
        this.isSaving.set(false);
      },
    });
  }

  // ── Helpers ──────────────────────────────────────────────────
  statusClass(variant: string): string   { return `status-${variant}`; }
  typeClass(variant: string): string     { return `type-${variant}`; }

  trackByMwo(_: number, row: MwoRow): string { return row.mwoID; }

  patchForm(patch: Partial<MwoForm>): void {
    this.form.update(f => ({ ...f, ...patch }));
  }
}
