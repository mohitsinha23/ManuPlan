import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import {
  InventoryService, CycleCountRow, LocationRow, CreateCycleCountDto, ResolveCycleCountDto,
} from '../inventory.service';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch,
  IconClipboardCheck, IconPlus,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// Bound to the "Record Count" modal form fields
interface CountForm {
  productID:   string;
  locationID:  string;
  physicalQty: number | null; // null means the field is empty / untouched
}

// Bound to the "Resolve" modal — Supervisor only
interface ResolveForm {
  countID: number;
  action:  'Confirmed' | 'Adjusted' | 'Disputed';
  reason:  string;
}

@Component({
  selector:    'app-cycle-counts-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './cycle-counts-page.html',
  styleUrl:    './cycle-counts-page.scss',
})
export class CycleCountsPage implements OnInit {
  private readonly svc        = inject(InventoryService); // provides cycle-count data and actions
  private readonly destroyRef = inject(DestroyRef);       // signals when this component is destroyed
  private readonly toast      = inject(ToastService);     // shows success/error notification toasts
  readonly auth               = inject(AuthService);      // provides the current user and role

  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    count:   IconClipboardCheck,
    plus:    IconPlus,
  };

  // ── State ────────────────────────────────────────────────────
  readonly allRows      = signal<CycleCountRow[]>([]); // full unfiltered list from the server
  readonly locations    = signal<LocationRow[]>([]);   // available locations for the form dropdown
  readonly isLoading    = signal(true);                // shows the loading spinner
  readonly errorMsg     = signal('');                  // non-empty means error banner is shown
  readonly search       = signal('');                  // text typed in the search box
  readonly statusFilter = signal<string>('All');       // filter dropdown: All | Pending | Confirmed …

  // Create modal
  readonly showCreate  = signal(false);                            // controls modal visibility
  readonly isCreating  = signal(false);                           // true while HTTP POST is in flight
  readonly countForm   = signal<CountForm>(this.emptyForm());     // bound to the modal form fields
  readonly createError = signal('');                              // inline error inside the modal

  // Resolve modal (Supervisor-only)
  readonly showResolve  = signal(false);                                  // controls modal visibility
  readonly isResolving  = signal(false);                                 // true while HTTP POST is in flight
  readonly resolveForm  = signal<ResolveForm>(this.emptyResolveForm());  // bound to the resolve form fields
  readonly resolveError = signal('');                                    // inline error inside the modal

  // ── Computed ─────────────────────────────────────────────────
  // filtered re-computes reactively whenever search or statusFilter changes
  readonly filtered = computed<CycleCountRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.statusFilter();
    return this.allRows().filter(row => {
      if (s !== 'All' && row.status.toLowerCase() !== s.toLowerCase()) return false;
      if (q && !`${row.productID} ${row.shortPid} ${row.locationID}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  // Counts rows with any variance — shown as a warning badge in the UI
  readonly discrepancyCount = computed(() =>
    this.allRows().filter(r => r.varianceClass !== 'var-ok').length
  );

  // canCreate guards the "Record Count" button — only privileged roles see it
  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // safe navigation if null
    return r === 'admin' || r === 'supervisor' || r === 'material';
  });

  /** Only Supervisors can resolve a discrepancy (matches backend [Authorize(Roles="Supervisor")]).
   *  Admin sees the row but cannot click "Resolve". */
  readonly canResolve = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // safe navigation if null
    return r === 'supervisor';
  });

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    this.loadLocations(); // pre-load locations for the form dropdown
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getCycleCounts().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load cycle counts. Check if the Inventory service is running.');
        this.isLoading.set(false);
      },
    });
  }

  private loadLocations(): void {
    this.svc.getLocations().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: locs => this.locations.set(locs) });
  }

  // ── Create Modal ──────────────────────────────────────────────

  openCreate(): void {
    this.countForm.set(this.emptyForm()); // reset form to blank values
    this.createError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isCreating()) return; // prevent closing while a save is in flight
    this.showCreate.set(false);
  }

  isFormValid(): boolean {
    const f = this.countForm();
    return !!(f.productID.trim() && f.locationID && f.physicalQty !== null && f.physicalQty >= 0); // converts to boolean
  }

  submitCreate(): void {
    if (!this.isFormValid() || this.isCreating()) return;

    const f = this.countForm();
    const dto: CreateCycleCountDto = {
      productID:  f.productID.trim(),
      locationID: Number(f.locationID),
      countedQty: f.physicalQty!, // non-null asserted — isFormValid() guarantees it
    };

    this.isCreating.set(true);
    this.createError.set('');

    this.svc.createCycleCount(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isCreating.set(false);
        this.showCreate.set(false);
        this.toast.success('Cycle count recorded successfully');
        this.fetch(); // reload list to show the new entry
      },
      error: (err: any) => {
        this.isCreating.set(false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to record cycle count'; // safe navigation if null
        this.createError.set(msg);
      },
    });
  }

  private emptyForm(): CountForm {
    return { productID: '', locationID: '', physicalQty: null };
  }

  private emptyResolveForm(): ResolveForm {
    return { countID: 0, action: 'Confirmed', reason: '' };
  }

  // ── Resolve Modal (Supervisor only) ──────────────────────────

  openResolve(row: CycleCountRow): void {
    if (!this.canResolve() || row.isResolved) return; // guard: already resolved rows are read-only
    this.resolveForm.set({
      countID: Number(row.countID),
      action:  'Confirmed',
      reason:  '',
    });
    this.resolveError.set('');
    this.showResolve.set(true);
  }

  closeResolve(): void {
    if (this.isResolving()) return; // prevent closing while a save is in flight
    this.showResolve.set(false);
  }

  isResolveValid(): boolean {
    const r = this.resolveForm();
    // Reason must be at least 5 characters to be meaningful
    return r.countID > 0 && !!r.action && r.reason.trim().length >= 5; // converts to boolean
  }

  setResolveAction(action: 'Confirmed' | 'Adjusted' | 'Disputed'): void {
    this.resolveForm.update(f => ({ ...f, action }));
  }

  setResolveReason(reason: string): void {
    this.resolveForm.update(f => ({ ...f, reason }));
  }

  submitResolve(): void {
    if (!this.isResolveValid() || this.isResolving()) return;

    const r = this.resolveForm();
    const dto: ResolveCycleCountDto = {
      action: r.action,
      reason: r.reason.trim(),
    };

    this.isResolving.set(true);
    this.resolveError.set('');

    this.svc.resolveCycleCount(r.countID, dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isResolving.set(false);
        this.showResolve.set(false);
        this.toast.success(`Cycle count ${r.action.toLowerCase()}`);
        this.fetch(); // reload to reflect the updated status
      },
      error: (err: any) => {
        this.isResolving.set(false);
        const msg = err?.error?.detail ?? err?.error?.message ?? err?.error?.title ?? 'Failed to resolve cycle count'; // safe navigation if null
        this.resolveError.set(msg);
      },
    });
  }

  // Shows a '+N' or '-N' label for the variance, or a checkmark for a match
  varianceLabel(row: CycleCountRow): string {
    if (row.variance === 0) return '✓ Match';
    return row.variance > 0 ? `+${row.variance}` : `${row.variance}`;
  }

  // trackByCount helps Angular avoid re-rendering unchanged rows
  trackByCount(_: number, row: CycleCountRow): string { return row.countID; }
}
