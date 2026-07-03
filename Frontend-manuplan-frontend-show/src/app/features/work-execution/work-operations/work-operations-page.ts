import { Component, OnInit, signal, computed, inject, DestroyRef, HostListener } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  WorkExecutionService, OperationRow, CreateProductionLogDto,
  WorkOrderRow, WorkCenterLookupDto, CreateWorkOperationDto,
} from '../../../core/services/work-execution.service';
import { IamService, UserRow } from '../../../core/services/iam.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { DEFAULT_GUID } from '../../../shared/constants/common.constants';
import {
  TablerIconComponent,
  IconTool, IconSearch, IconRefresh, IconAlertTriangle,
  IconPlayerPlay, IconCheck, IconChartLine, IconPlus,
  IconCalendar, IconClock,
} from '@tabler/icons-angular';
import { Card } from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

type StatusFilter = 'All' | 'Pending' | 'In Progress' | 'On Hold' | 'Completed';

// LogForm captures production output quantities when completing or logging an operation
interface LogForm {
  qtyProduced: number | null;
  scrapQty:    number | null;
  notes:       string;
}

interface CreateForm {
  woid:              string;
  opSeq:             number | null;
  allocatedHours:    number | null;
  workCenterID:      string;
  assignedToFK:      string;
  plannedStartDate:  string;
  plannedStartTime:  string;
  plannedEndDate:    string;
  plannedEndTime:    string;
}

@Component({
  selector: 'app-work-operations-page',
  standalone: true,
  templateUrl: './work-operations-page.html',
  styleUrl: './work-operations-page.scss',
  imports: [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
})
export class WorkOperationsPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(WorkExecutionService);   // operations + production log API
  private readonly iam        = inject(IamService);             // user/operator list for dropdowns
  private readonly destroyRef = inject(DestroyRef);             // triggers cleanup on destroy
  private readonly toast      = inject(ToastService);           // show success/error toasts
  readonly auth               = inject(AuthService);            // current user + role

  readonly icons = {
    ops:      IconTool,
    search:   IconSearch,
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    start:    IconPlayerPlay,
    complete: IconCheck,
    log:      IconChartLine,
    add:      IconPlus,
    calendar: IconCalendar,
    clock:    IconClock,
  };

  readonly statuses: StatusFilter[] = ['All', 'Pending', 'In Progress', 'On Hold', 'Completed'];

  // ── State ───────────────────────────────────────────────────
  readonly allRows      = signal<OperationRow[]>([]);    // full unfiltered list from API
  readonly isLoading    = signal(true);                  // shows spinner while fetching
  readonly errorMsg     = signal('');                    // displayed if fetch fails
  readonly search       = signal('');                    // text filter bound to search input
  readonly statusFilter = signal<StatusFilter>('All');   // status tab selection
  readonly currentPage  = signal(1);                     // active page number
  readonly pageSize     = signal(25);                    // rows per page
  // Set of operation IDs currently being updated — prevents concurrent status changes
  readonly updatingIds  = signal(new Set<string>());

  // ── Role ────────────────────────────────────────────────────
  readonly canAct = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'supervisor' || r === 'operator';
  });

  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'supervisor';
  });

  // ── Computed ────────────────────────────────────────────────
  readonly filtered = computed<OperationRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.statusFilter();
    return this.allRows().filter(row => {
      if (s !== 'All' && row.status !== s) return false;
      if (q && !`${row.shortWoid} ${row.shortOpId} ${row.workCenterID}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize()))
  );

  readonly paged = computed<OperationRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize();
    return this.filtered().slice(start, start + this.pageSize());
  });

  readonly totalCount      = computed(() => this.allRows().length);
  readonly shownCount      = computed(() => this.filtered().length);
  readonly inProgressCount = computed(() =>
    this.allRows().filter(r => r.status === 'In Progress').length
  );

  // ── Lifecycle ───────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getOperations().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
        this.currentPage.set(1);
      },
      error: () => {
        this.errorMsg.set('Failed to load operations. Check if the WorkExecution service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Status actions ──────────────────────────────────────────
  // Returns the next valid action for a given status — drives the action button label
  nextAction(status: string): { label: string; newStatus: string } | null {
    if (status === 'Pending')     return { label: 'Start',    newStatus: 'InProgress' };
    if (status === 'In Progress') return { label: 'Complete', newStatus: 'Completed'  };
    if (status === 'On Hold')     return { label: 'Resume',   newStatus: 'InProgress' };
    return null;
  }

  changeOpStatus(op: OperationRow, newStatus: string): void {
    if (this.isUpdating(op.opID)) return;

    // If completing operation, open modal to capture output quantities
    if (newStatus === 'Completed') {
      this.openCompleteModal(op);
      return;
    }

    // For other status changes (Start), proceed directly
    this.markUpdating(op.opID, true);
    this.svc.updateOperationStatus(op.opID, { status: newStatus }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        // Log a Start or Stop event (not for Resume from On Hold — no duplicate start log)
        if (op.status !== 'On Hold') {
          const eventType: 'Start' | 'Stop' = newStatus === 'InProgress' ? 'Start' : 'Stop';
          const logDto: CreateProductionLogDto = {
            WOID:          op.woid,
            OpID:          op.opID,
            EventType:     eventType,
            DetailsJSON:   JSON.stringify({}),
            PerformedByFK: this.auth.user()?.userId ?? DEFAULT_GUID, // safe navigation if null / fallback if null
          };
          this.svc.createProductionLog(logDto).pipe(
            takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
          ).subscribe();
        }

        const label = newStatus === 'InProgress' ? 'started' : 'completed';
        this.toast.success(`Operation ${op.shortOpId} ${label}`);
        this.markUpdating(op.opID, false);
        this.fetch();
      },
      error: () => {
        this.toast.error(`Failed to update ${op.shortOpId}`);
        this.markUpdating(op.opID, false);
      },
    });
  }

  isUpdating(opId: string): boolean { return this.updatingIds().has(opId); }

  private markUpdating(opId: string, val: boolean): void {
    const ids = new Set(this.updatingIds());
    val ? ids.add(opId) : ids.delete(opId);
    this.updatingIds.set(ids);
  }

  // ── Complete Operation modal ──────────────────────────────────
  readonly showCompleteModal = signal(false);
  readonly isCompleting      = signal(false);
  readonly completeForm      = signal<LogForm>({ qtyProduced: null, scrapQty: null, notes: '' });
  completeOp: OperationRow | null = null;

  // ── Log Output modal ────────────────────────────────────────
  readonly showLogModal = signal(false);
  readonly isLogging    = signal(false);
  readonly logForm      = signal<LogForm>({ qtyProduced: null, scrapQty: null, notes: '' });
  logOp: OperationRow | null = null;

  openCompleteModal(op: OperationRow): void {
    this.completeOp = op;
    this.completeForm.set({ qtyProduced: null, scrapQty: null, notes: '' });
    this.showCompleteModal.set(true);
  }

  closeCompleteModal(): void {
    if (this.isCompleting()) return;
    this.showCompleteModal.set(false);
    this.completeOp = null;
  }

  isCompleteFormValid(): boolean {
    const f = this.completeForm();
    return f.qtyProduced !== null && f.qtyProduced > 0;
  }

  submitCompleteOperation(): void {
    if (!this.completeOp || !this.isCompleteFormValid() || this.isCompleting()) return;
    const f = this.completeForm();
    this.isCompleting.set(true);
    this.markUpdating(this.completeOp.opID, true);

    // Send operation completion with OutputQty, ScrapQty, and ActualTime
    this.svc.updateOperationStatus(this.completeOp.opID, {
      status: 'Completed',
      outputQty: f.qtyProduced ?? 0,  // fallback if null
      scrapQty: f.scrapQty ?? 0,      // fallback if null
      actualTime: 0
    }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        const logDto: CreateProductionLogDto = {
          WOID:          this.completeOp!.woid,
          OpID:          this.completeOp!.opID,
          EventType:     'Stop',
          DetailsJSON:   JSON.stringify({ qtyProduced: f.qtyProduced ?? 0, scrapQty: f.scrapQty ?? 0, notes: f.notes || undefined }),
          PerformedByFK: this.auth.user()?.userId ?? DEFAULT_GUID, // safe navigation if null / fallback if null
        };
        this.svc.createProductionLog(logDto).pipe(
          takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
        ).subscribe();

        this.toast.success(`Operation ${this.completeOp!.shortOpId} completed with ${f.qtyProduced} units`);
        this.isCompleting.set(false);
        this.markUpdating(this.completeOp!.opID, false);
        this.showCompleteModal.set(false);
        this.completeOp = null;
        this.fetch();
      },
      error: (err: any) => {
        this.isCompleting.set(false);
        this.markUpdating(this.completeOp!.opID, false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to complete operation.'; // safe navigation if null / fallback if null
        this.toast.error(msg);
      },
    });
  }

  openLogModal(op: OperationRow): void {
    this.logOp = op;
    this.logForm.set({ qtyProduced: null, scrapQty: null, notes: '' });
    this.showLogModal.set(true);
  }

  closeLogModal(): void {
    if (this.isLogging()) return;
    this.showLogModal.set(false);
    this.logOp = null;
  }

  isLogFormValid(): boolean {
    const f = this.logForm();
    return f.qtyProduced !== null && f.qtyProduced >= 0;
  }

  submitLog(): void {
    if (!this.logOp || !this.isLogFormValid() || this.isLogging()) return;
    const f = this.logForm();
    this.isLogging.set(true);

    const details = {
      qtyProduced: f.qtyProduced ?? 0,    // fallback if null
      scrapQty:    f.scrapQty   ?? 0,     // fallback if null
      notes:       f.notes      || undefined,
    };

    // EventType 'Output' = mid-operation output record (not a completion)
    const dto: CreateProductionLogDto = {
      WOID:          this.logOp.woid,
      OpID:          this.logOp.opID,
      EventType:     'Output',
      DetailsJSON:   JSON.stringify(details),
      PerformedByFK: this.auth.user()?.userId ?? DEFAULT_GUID, // safe navigation if null / fallback if null
    };

    this.svc.createProductionLog(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`Output logged for ${this.logOp!.shortOpId}`);
        this.isLogging.set(false);
        this.showLogModal.set(false);
        this.logOp = null;
      },
      error: (err: any) => {
        this.isLogging.set(false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to log output.'; // safe navigation if null / fallback if null
        this.toast.error(msg);
      },
    });
  }

  // ── Create Operation modal ──────────────────────────────────
  readonly showCreateModal   = signal(false);
  readonly isCreating        = signal(false);
  readonly modalLoading      = signal(false);
  readonly releasedWorkOrders = signal<WorkOrderRow[]>([]);   // only Released WOs shown in dropdown
  readonly workCenters       = signal<WorkCenterLookupDto[]>([]);
  readonly users             = signal<UserRow[]>([]);          // active operators for assignment
  readonly createForm        = signal<CreateForm>({
    woid: '', opSeq: null, allocatedHours: null,
    workCenterID: '', assignedToFK: '',
    plannedStartDate: '', plannedStartTime: '',
    plannedEndDate: '', plannedEndTime: '',
  });

  openCreateModal(): void {
    this.resetCreateForm();
    this.showCreateModal.set(true);
    this.loadModalData();
  }

  closeCreateModal(): void {
    if (this.isCreating()) return;
    this.showCreateModal.set(false);
    this.resetCreateForm();
  }

  resetCreateForm(): void {
    this.createForm.set({
      woid: '', opSeq: null, allocatedHours: null,
      workCenterID: '', assignedToFK: '',
      plannedStartDate: '', plannedStartTime: '',
      plannedEndDate: '', plannedEndTime: '',
    });
  }

  // Loads dropdown data for the create modal — only Released WOs and Active Operators shown
  loadModalData(): void {
    this.modalLoading.set(true);
    forkJoin({
      workOrders:  this.svc.getWorkOrders(),
      workCenters: this.svc.getWorkCentersForDropdown(),
      users:       this.iam.getUsers(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ // auto-unsubscribe on destroy
      next: ({ workOrders, workCenters, users }) => {
        this.releasedWorkOrders.set(workOrders.filter(wo => wo.status === 'Released'));
        this.workCenters.set(workCenters.filter(wc => wc.status.toLowerCase() === 'active'));
        this.users.set(users.filter(u => u.status === 'Active' && u.role.toLowerCase() === 'operator'));
        this.modalLoading.set(false);
      },
      error: () => {
        this.modalLoading.set(false);
        this.toast.error('Failed to load form data.');
      },
    });
  }

  isCreateFormValid(): boolean {
    const f = this.createForm();
    if (!f.woid || !f.workCenterID) return false;
    if (!f.opSeq || f.opSeq <= 0) return false;
    if (!f.allocatedHours || f.allocatedHours <= 0) return false;
    if (!f.assignedToFK) return false;
    if (!f.plannedStartDate || !f.plannedStartTime) return false;
    if (!f.plannedEndDate || !f.plannedEndTime) return false;
    const start = new Date(`${f.plannedStartDate}T${f.plannedStartTime}`);
    const end   = new Date(`${f.plannedEndDate}T${f.plannedEndTime}`);
    if (isNaN(start.getTime()) || isNaN(end.getTime())) return false;
    // Allow up to 5 minutes in the past to account for form fill time
    const minStart = new Date(Date.now() - 5 * 60 * 1000);
    if (start <= minStart) return false;
    if (end <= start) return false;
    return true;
  }

  submitCreateOperation(): void {
    if (!this.isCreateFormValid() || this.isCreating()) return;
    const f = this.createForm();
    this.isCreating.set(true);

    const dto: CreateWorkOperationDto = {
      WOID:           f.woid,
      OpSeq:          f.opSeq!,                                // non-null asserted after isCreateFormValid
      WorkCenterID:   f.workCenterID,
      PlannedStartAt: new Date(`${f.plannedStartDate}T${f.plannedStartTime}`).toISOString(),
      PlannedEndAt:   new Date(`${f.plannedEndDate}T${f.plannedEndTime}`).toISOString(),
      AllocatedHours: f.allocatedHours!,                       // non-null asserted after isCreateFormValid
      ...(f.assignedToFK ? { AssignedToFK: f.assignedToFK } : {}),
    };

    this.svc.createOperation(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success('Operation created successfully');
        this.isCreating.set(false);
        this.showCreateModal.set(false);
        this.resetCreateForm();
        this.fetch();
      },
      error: (err: any) => {
        this.isCreating.set(false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to create operation.'; // safe navigation if null / fallback if null
        this.toast.error(msg);
      },
    });
  }

  getTodayDate(): string {
    const now = new Date();
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
  }

  // ── Custom time picker ──────────────────────────────────────
  readonly hours   = Array.from({length: 24}, (_, i) => i.toString().padStart(2, '0'));
  readonly minutes = ['00', '05', '10', '15', '20', '25', '30', '35', '40', '45', '50', '55'];

  readonly showStartTimePicker = signal(false);
  readonly showEndTimePicker   = signal(false);

  // Viewport coords for fixed-position dropdowns (escape modal overflow clipping)
  readonly startPickerTop  = signal(0);
  readonly startPickerLeft = signal(0);
  readonly endPickerTop    = signal(0);
  readonly endPickerLeft   = signal(0);

  // Clicking anywhere outside the pickers closes them
  @HostListener('document:click')
  closeTimePickers(): void {
    this.showStartTimePicker.set(false);
    this.showEndTimePicker.set(false);
  }

  getHour(t: string): string { return t ? t.split(':')[0] : ''; }
  getMin(t: string): string  { return t ? t.split(':')[1] : ''; }

  openStartTimePicker(e: MouseEvent): void {
    e.stopPropagation();
    const opening = !this.showStartTimePicker();
    this.showStartTimePicker.set(opening);
    this.showEndTimePicker.set(false);
    if (opening) {
      const rect = (e.currentTarget as HTMLElement).getBoundingClientRect();
      this.startPickerTop.set(rect.bottom + 4);
      this.startPickerLeft.set(rect.left);
      setTimeout(() => this.scrollToActive('.time-start-drop'), 0);
    }
  }

  openEndTimePicker(e: MouseEvent): void {
    e.stopPropagation();
    const opening = !this.showEndTimePicker();
    this.showEndTimePicker.set(opening);
    this.showStartTimePicker.set(false);
    if (opening) {
      const rect = (e.currentTarget as HTMLElement).getBoundingClientRect();
      this.endPickerTop.set(rect.bottom + 4);
      this.endPickerLeft.set(rect.left);
      setTimeout(() => this.scrollToActive('.time-end-drop'), 0);
    }
  }

  // Scrolls the picker column so the currently selected hour/minute is visible
  private scrollToActive(selector: string): void {
    document.querySelectorAll(`${selector} .tp-col-list`).forEach(col => {
      const active = col.querySelector('.tp-opt-active') as HTMLElement | null;
      if (active) active.scrollIntoView({ block: 'center', behavior: 'instant' });
    });
  }

  selectStartHour(h: string): void {
    const f = this.createForm();
    const m = this.getMin(f.plannedStartTime) || '00';
    this.createForm.set({ ...f, plannedStartTime: `${h}:${m}` });
  }

  selectStartMin(m: string): void {
    const f = this.createForm();
    const h = this.getHour(f.plannedStartTime) || '00';
    this.createForm.set({ ...f, plannedStartTime: `${h}:${m}` });
    this.showStartTimePicker.set(false);
  }

  selectEndHour(h: string): void {
    const f = this.createForm();
    const m = this.getMin(f.plannedEndTime) || '00';
    this.createForm.set({ ...f, plannedEndTime: `${h}:${m}` });
  }

  selectEndMin(m: string): void {
    const f = this.createForm();
    const h = this.getHour(f.plannedEndTime) || '00';
    this.createForm.set({ ...f, plannedEndTime: `${h}:${m}` });
    this.showEndTimePicker.set(false);
  }

  resetFilters(): void {
    this.search.set('');
    this.statusFilter.set('All');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  trackByOpId(_: number, row: OperationRow): string { return row.opID; }
}
