import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { WorkExecutionService } from '../../../core/services/work-execution.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  WorkCentersService, WorkCenterRow,
  WcCreatePayload, WcUpdatePayload, WcType, WcStatus,
} from './work-centers.service';
import { Pill } from '../../../shared/components/pill/pill';
import { Modal } from '../../../shared/components/modal/modal';
import {
  IconPlus, IconDownload, IconEdit, IconTrash,
  IconRefresh, IconBuilding, IconAlertCircle,
  IconX, IconCheck, IconTool, IconLock,
  IconCpu, IconBuildingFactory2, IconBrush, IconShieldCheck, IconPackage,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

type FilterTab = 'All' | 'Active' | 'Inactive' | 'UnderMaintenance';
type ModalMode  = 'create' | 'edit';

// Preset shift patterns — Planner can pick one or write custom JSON
interface ShiftPreset {
  label: string;
  json:  string;
  count: number;   // how many shifts this preset requires (1 | 2 | 3)
}

@Component({
  selector:    'app-work-centers-page',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, Pill, Modal, TranslocoModule],
  templateUrl: './work-centers-page.html',
  styleUrl:    './work-centers-page.scss',
})
export class WorkCentersPage implements OnInit {

  readonly svc          = inject(WorkCentersService);        // inject provides work center data signals and CRUD
  readonly auth         = inject(AuthService);               // inject provides current user role for edit guards
  private readonly workExecSvc = inject(WorkExecutionService); // inject provides hold-operations API call
  private readonly toast       = inject(ToastService);        // inject provides success/error toast notifications

  // Icons
  readonly iconPlus     = IconPlus;
  readonly iconDownload = IconDownload;
  readonly iconEdit     = IconEdit;
  readonly iconTrash    = IconTrash;
  readonly iconRefresh  = IconRefresh;
  readonly iconBuilding = IconBuilding;
  readonly iconAlert    = IconAlertCircle;
  readonly iconX        = IconX;
  readonly iconCheck    = IconCheck;
  readonly iconTool     = IconTool;
  readonly iconLock     = IconLock;

  // ── Type icon map (SVG icons per work-center type) ───────
  private readonly typeIconMap: Record<string, any> = {
    machine:   IconCpu,
    assembly:  IconBuildingFactory2,
    paint:     IconBrush,
    quality:   IconShieldCheck,
    warehouse: IconPackage,
  };

  // Returns the appropriate Tabler icon for a given work center type
  getTypeIcon(type: string): any {
    return this.typeIconMap[type.toLowerCase()] ?? IconBuilding;
  }

  // ── Filter & search ──────────────────────────────────────
  activeFilter = signal<FilterTab>('All'); // currently selected status tab
  searchQuery  = signal('');               // text typed into the search box

  filteredRows = computed(() => {
    const rows   = this.svc.data()?.rows ?? [];
    const filter = this.activeFilter();
    const q      = this.searchQuery().toLowerCase().trim();
    return rows
      .filter(r => filter === 'All' || r.status === filter)
      .filter(r => !q ||
        r.name.toLowerCase().includes(q)     ||
        r.type.toLowerCase().includes(q)     ||
        r.location.toLowerCase().includes(q) ||
        r.wcIDShort.toLowerCase().includes(q)
      );
  });

  // ── Modal ────────────────────────────────────────────────
  showModal    = signal(false);
  modalMode    = signal<ModalMode>('create');
  modalLoading = signal(false);
  modalError   = signal<string | null>(null);

  editRow: WorkCenterRow | null = null;

  // ── Form fields ──────────────────────────────────────────────
  fName          = '';
  fType          = 0;    // 0=Machine, 1=Assembly, 2=Paint, 3=Quality, 4=Warehouse
  fCapacityUnits = 8;    // total hours per day derived from shift selection
  fLocation      = '';
  fShiftJSON     = '';   // serialized shift pattern sent to backend

  // Shift pattern fields — drives both the visual picker and the serialized JSON
  fMaxShifts      = 1;                       // max selectable shifts (set by preset)
  fSelectedShifts: string[] = ['Morning'];   // which shifts are active
  fShiftName      = 'Morning';
  fShiftStartTime = '08:00';
  fShiftEndTime   = '16:00';
  fWorkingDays    = [1, 2, 3, 4, 5];
  fHoursPerDay    = 8;
  fDaysPerWeek    = 5;

  // ── Status transition ────────────────────────────────────
  transitioningIds = signal(new Set<string>());

  // ── Deactivate confirm ───────────────────────────────────
  showDeactivateConfirm = signal(false);
  deactivatingRow: WorkCenterRow | null = null;
  deactivateLoading = signal(false);
  deactivateError   = signal<string | null>(null);

  // ── Delete confirm ───────────────────────────────────────
  showDeleteConfirm = signal(false);
  deletingRow: WorkCenterRow | null = null;
  deleteLoading = signal(false);

  // ── Role checks ──────────────────────────────────────────
  get canEdit(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner';
  }
  // Maintenance role can also change work center status (e.g. set Under Maintenance)
  get canChangeStatus(): boolean {
    const r = (this.auth.role() ?? '').toLowerCase(); // fallback if null
    return r === 'admin' || r === 'planner' || r === 'supervisor' || r === 'maintenance';
  }
  get isAdmin(): boolean {
    return (this.auth.role() ?? '').toLowerCase() === 'admin'; // fallback if null
  }

  readonly typeOptions = [
    { label: 'Machine',   value: 0, icon: 'ti-settings-2' },
    { label: 'Assembly',  value: 1, icon: 'ti-tools'       },
    { label: 'Paint',     value: 2, icon: 'ti-paint'       },
    { label: 'Quality',   value: 3, icon: 'ti-shield-check'},
    { label: 'Warehouse', value: 4, icon: 'ti-package'     },
  ];

  // Predefined shift patterns — selecting one auto-fills related form fields
  readonly shiftPresets: ShiftPreset[] = [
    { label: 'Single shift (8h)',  count: 1, json: '{"shifts":["Morning"],"hoursPerDay":8,"daysPerWeek":5}' },
    { label: 'Double shift (16h)', count: 2, json: '{"shifts":["Morning","Afternoon"],"hoursPerDay":16,"daysPerWeek":6}' },
    { label: 'Triple shift (24h)', count: 3, json: '{"shifts":["Morning","Afternoon","Night"],"hoursPerDay":24,"daysPerWeek":7}' },
  ];

  // True when at least one shift and one working day are selected
  get shiftJsonValid(): boolean {
    return this.fSelectedShifts.length > 0 && this.fWorkingDays.length > 0;
  }

  isShiftSelected(name: string): boolean {
    return this.fSelectedShifts.includes(name);
  }

  // Rebuilds fShiftJSON from current shift selections — called after any picker change
  syncShiftJSON(): void {
    const sorted = this.sortedShifts();

    // Auto-derive display fields from selection
    this.fShiftName      = sorted.join(', ');
    this.fShiftStartTime = this.SHIFT_TIMES[sorted[0]]?.start ?? '08:00';
    this.fShiftEndTime   = this.SHIFT_TIMES[sorted[sorted.length - 1]]?.end ?? '16:00';
    this.fHoursPerDay    = sorted.length * 8;
    this.fCapacityUnits  = this.fHoursPerDay;
    this.fDaysPerWeek    = this.fWorkingDays.length;

    this.fShiftJSON = JSON.stringify({
      shifts:      sorted,
      hoursPerDay: this.fHoursPerDay,
      daysPerWeek: this.fDaysPerWeek,
    });
  }

  // Parses an existing ShiftPatternJSON back into form fields (used when opening edit modal)
  parseShiftJSON(json: string): void {
    try {
      const p      = JSON.parse(json);
      const raw    = (p.shifts ?? p.Shifts ?? []) as any[];
      const names  = raw.map((s: any) => typeof s === 'string' ? s : (s.name ?? 'Morning'));
      this.fSelectedShifts = names.length > 0 ? names : ['Morning'];
      this.fMaxShifts      = this.fSelectedShifts.length;
      this.fHoursPerDay    = p.hoursPerDay ?? p.HoursPerDay ?? this.fSelectedShifts.length * 8;
      this.fDaysPerWeek    = p.daysPerWeek ?? p.DaysPerWeek ?? 5;
      this.fCapacityUnits  = this.fHoursPerDay;
      this.fShiftName      = this.fSelectedShifts[0];
    } catch {
      // Invalid JSON — reset to safe defaults
      this.fMaxShifts      = 1;
      this.fSelectedShifts = ['Morning'];
      this.fShiftName      = 'Morning';
      this.fHoursPerDay    = 8;
      this.fDaysPerWeek    = 5;
      this.fCapacityUnits  = 8;
    }
    this.syncShiftJSON();
  }

  ngOnInit(): void { this.svc.loadPage(); }

  setFilter(f: string): void {
    this.activeFilter.set(f as FilterTab);
    this.searchQuery.set('');
  }

  // Apply a preset — sets max shifts and selects the first N shift names
  applyPreset(preset: ShiftPreset): void {
    this.fMaxShifts      = preset.count;
    this.fSelectedShifts = ['Morning', 'Afternoon', 'Night'].slice(0, preset.count);
    this.syncShiftJSON();
  }

  // Toggle a shift on/off — enforces the fMaxShifts ceiling by dropping the oldest selection
  selectShift(name: string): void {
    if (this.fMaxShifts === 3) return;  // triple: all fixed
    const already = this.fSelectedShifts.includes(name);
    if (already) {
      if (this.fSelectedShifts.length > 1) {
        this.fSelectedShifts = this.fSelectedShifts.filter(s => s !== name);
      }
    } else {
      if (this.fSelectedShifts.length < this.fMaxShifts) {
        this.fSelectedShifts = [...this.fSelectedShifts, name];
      } else {
        // Swap oldest shift for the newly selected one
        this.fSelectedShifts = [...this.fSelectedShifts.slice(1), name];
      }
    }
    this.syncShiftJSON();
  }

  toggleDay(day: number): void {
    const index = this.fWorkingDays.indexOf(day);
    if (index > -1) {
      this.fWorkingDays.splice(index, 1);
    } else {
      this.fWorkingDays.push(day);
      this.fWorkingDays.sort((a, b) => a - b);
    }
    this.syncShiftJSON();
  }

  isWorkingDay(day: number): boolean {
    return this.fWorkingDays.includes(day);
  }

  // Canonical shift order ensures JSON is always Morning → Afternoon → Night
  private readonly SHIFT_ORDER = ['Morning', 'Afternoon', 'Night'];

  private readonly SHIFT_TIMES: Record<string, { start: string; end: string }> = {
    Morning:   { start: '08:00', end: '16:00' },
    Afternoon: { start: '16:00', end: '00:00' },
    Night:     { start: '00:00', end: '08:00' },
  };

  private sortedShifts(): string[] {
    return [...this.fSelectedShifts].sort(
      (a, b) => this.SHIFT_ORDER.indexOf(a) - this.SHIFT_ORDER.indexOf(b)
    );
  }

  // ── Open create ──────────────────────────────────────────
  openCreate(): void {
    this.modalMode.set('create');
    this.editRow        = null;
    this.fName          = '';
    this.fType          = 0;
    this.fCapacityUnits  = 8;
    this.fLocation       = '';
    this.fMaxShifts      = 1;
    this.fSelectedShifts = ['Morning'];
    this.fShiftName      = 'Morning';
    this.fShiftStartTime = '08:00';
    this.fShiftEndTime   = '16:00';
    this.fWorkingDays    = [1, 2, 3, 4, 5];
    this.syncShiftJSON();
    this.modalError.set(null);
    this.showModal.set(true);
  }

  // ── Open edit ────────────────────────────────────────────
  openEdit(row: WorkCenterRow): void {
    this.modalMode.set('edit');
    this.editRow        = row;
    this.fName          = row.name;
    this.fType          = this.typeToNum(row.type);
    this.fCapacityUnits = row.capacityUnits;
    this.fLocation      = row.location;
    // Re-hydrate shift picker from the stored JSON string
    this.parseShiftJSON(row.shiftRaw || '{}');
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    if (this.modalLoading()) return;
    this.showModal.set(false);
    this.editRow = null;
  }

  // ── Submit ───────────────────────────────────────────────
  onSubmit(): void {
    this.modalError.set(null);

    if (!this.fName.trim()) {
      this.modalError.set('Name is required.'); return;
    }
    if (this.fCapacityUnits <= 0) {
      this.modalError.set('Capacity units must be greater than 0.'); return;
    }
    if (!this.fLocation.trim()) {
      this.modalError.set('Location is required.'); return;
    }
    if (!this.shiftJsonValid) {
      this.modalError.set('Shift pattern is not valid JSON.'); return;
    }

    this.modalLoading.set(true);

    if (this.modalMode() === 'create') {
      const payload: WcCreatePayload = {
        name:            this.fName.trim(),
        type:            Number(this.fType),
        capacityUnits:   Number(this.fCapacityUnits),
        shiftPatternJSON: this.fShiftJSON.trim(),
        location:        this.fLocation.trim(),
      };
      this.svc.create(payload).subscribe({
        next: () => { this.modalLoading.set(false); this.showModal.set(false); this.svc.loadPage(); },
        error: (err: any) => {
          this.modalLoading.set(false);
          this.modalError.set(err?.error?.message ?? err?.error?.Message ?? 'Failed to create work center.');
        },
      });
    } else {
      const payload: WcUpdatePayload = {
        name:            this.fName.trim(),
        capacityUnits:   Number(this.fCapacityUnits),
        shiftPatternJSON: this.fShiftJSON.trim(),
        location:        this.fLocation.trim(),
      };
      this.svc.update(this.editRow!.wcID, payload).subscribe({
        next: () => { this.modalLoading.set(false); this.showModal.set(false); this.svc.loadPage(); },
        error: (err: any) => {
          this.modalLoading.set(false);
          this.modalError.set(err?.error?.message ?? err?.error?.Message ?? 'Failed to update work center.');
        },
      });
    }
  }

  // ── Status transitions ───────────────────────────────────
  setActive(row: WorkCenterRow):    void { this.transition(row, 0); }
  setInactive(row: WorkCenterRow):  void { this.transition(row, 1); }
  setMaintenance(row: WorkCenterRow): void { this.transition(row, 2); }

  private transition(row: WorkCenterRow, newStatus: 0 | 1 | 2): void {
    const ids = new Set(this.transitioningIds());
    ids.add(row.wcID);
    this.transitioningIds.set(ids);

    this.svc.updateStatus(row.wcID, { status: newStatus }).subscribe({
      next: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.wcID);
        this.transitioningIds.set(done);
        this.svc.loadPage();

        // When entering maintenance, automatically hold any in-progress operations
        if (newStatus === 2) {
          this.workExecSvc.holdOperationsByWorkCenter(row.wcID).subscribe({
            next: () => {
              this.toast.success(
                `"${row.name}" is under maintenance — all in-progress operations placed on hold.`
              );
            },
            error: () => {
              this.toast.error(
                `"${row.name}" set to maintenance, but some operations could not be held. Please check manually.`
              );
            },
          });
        }
      },
      error: () => {
        const done = new Set(this.transitioningIds());
        done.delete(row.wcID);
        this.transitioningIds.set(done);
      },
    });
  }

  isTransitioning(id: string): boolean {
    return this.transitioningIds().has(id);
  }

  // ── Deactivate (requires maintenance first) ──────────────
  requestDeactivate(row: WorkCenterRow): void {
    this.deactivatingRow = row;
    this.deactivateError.set(null);
    this.showDeactivateConfirm.set(true);
  }

  dismissDeactivate(): void {
    if (this.deactivateLoading()) return;
    this.deactivatingRow = null;
    this.showDeactivateConfirm.set(false);
  }

  confirmDeactivate(): void {
    if (!this.deactivatingRow) return;
    this.deactivateLoading.set(true);
    this.deactivateError.set(null);
    const row = this.deactivatingRow;
    const ids = new Set(this.transitioningIds());
    ids.add(row.wcID);
    this.transitioningIds.set(ids);

    this.svc.updateStatus(row.wcID, { status: 1 }).subscribe({
      next: () => {
        this.deactivateLoading.set(false);
        this.showDeactivateConfirm.set(false);
        this.deactivatingRow = null;
        const done = new Set(this.transitioningIds());
        done.delete(row.wcID);
        this.transitioningIds.set(done);
        this.svc.loadPage();
      },
      error: (err: any) => {
        this.deactivateLoading.set(false);
        const done = new Set(this.transitioningIds());
        done.delete(row.wcID);
        this.transitioningIds.set(done);
        this.deactivateError.set(
          err?.error?.message ?? err?.error?.Message ?? 'Failed to deactivate work center.'
        );
      },
    });
  }

  // ── Delete ───────────────────────────────────────────────
  confirmDelete(row: WorkCenterRow): void {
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
    this.svc.delete(this.deletingRow.wcID).subscribe({
      next: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
        this.deletingRow = null;
        this.svc.loadPage();
      },
      error: () => {
        this.deleteLoading.set(false);
        this.showDeleteConfirm.set(false);
      },
    });
  }

  // ── Export ───────────────────────────────────────────────
  onExport(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const headers = ['WC ID', 'Name', 'Type', 'Capacity', 'Location', 'Shift', 'Status'];
    const csv = [
      headers.join(','),
      ...rows.map(r => [
        r.wcIDShort, `"${r.name}"`, r.type,
        r.capacityUnits, `"${r.location}"`, `"${r.shiftLabel}"`,
        this.svc.statusLabel(r.status)
      ].join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const a    = document.createElement('a');
    a.href     = URL.createObjectURL(blob);
    a.download = `work-centers-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  onBackdropClick(e: MouseEvent, sig: any): void {
    if ((e.target as HTMLElement).classList.contains('wc-overlay')) {
      if (!this.modalLoading()) sig.set(false);
    }
  }

  // Maps display type string back to numeric enum value for the API payload
  private typeToNum(t: WcType): number {
    const map: Record<WcType, number> = {
      Machine: 0, Assembly: 1, Paint: 2, Quality: 3, Warehouse: 4
    };
    return map[t] ?? 0;
  }
}
