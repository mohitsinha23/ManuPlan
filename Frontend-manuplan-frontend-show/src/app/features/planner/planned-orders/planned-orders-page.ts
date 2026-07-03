import {
  Component, inject, signal, computed, OnInit, HostListener
} from '@angular/core';
import { ActivatedRoute }  from '@angular/router';
import { CommonModule }    from '@angular/common';
import { PlannedOrdersService, WoGroup, PoRow } from './planned-orders.service';
import { Pill }            from '../../../shared/components/pill/pill';
import { Modal }           from '../../../shared/components/modal/modal';
import { ToastService }    from '../../../core/toast/toast.service';
import { TranslocoModule } from '@jsverse/transloco';
import {
  IconChevronRight, IconChevronDown, IconRefresh, IconRocket, IconCircleCheck,
  IconDotsVertical, IconBan, TablerIconComponent,
} from '@tabler/icons-angular';

@Component({
  selector:    'app-planned-orders-page',
  standalone:  true,
  imports:     [CommonModule, Pill, Modal, TranslocoModule, TablerIconComponent],
  templateUrl: './planned-orders-page.html',
  styleUrl:    './planned-orders-page.scss',
})
export class PlannedOrdersPage implements OnInit {

  readonly po    = inject(PlannedOrdersService); // inject provides WO/PO data signals and status update
  readonly route = inject(ActivatedRoute);       // inject provides ?runID= query param
  private readonly toast = inject(ToastService); // inject provides success/error toast notifications

  // Icons
  readonly iconChevRight = IconChevronRight;
  readonly iconChevDown  = IconChevronDown;
  readonly iconRefresh   = IconRefresh;
  readonly iconRocket    = IconRocket;
  readonly iconCheck     = IconCircleCheck;
  readonly iconDots      = IconDotsVertical;
  readonly iconBan       = IconBan;

  // Expanded WO groups — tracks which run rows are open in the accordion
  expandedIds = new Set<string>();

  // Status update loading per planID
  updatingIds = signal(new Set<string>());

  // Filter — auto-set from ?runID= query param when navigating from MRP Runs page
  filterRunID = signal<string>('');

  // ── WO Release Confirmation Modal ────────────────────────────
  readonly showReleaseConfirm = signal(false);             // shows the confirmation dialog
  readonly pendingGroup       = signal<WoGroup | null>(null); // WO group awaiting release
  readonly releaseError       = signal('');                // inline error inside confirm modal

  // ── Getters to avoid 'as any' in template ────────────────────
  // These bridge the typed service signals to template-friendly properties
  get isLoading(): boolean       { return !!(this.po as any).loading(); } // !! converts to boolean
  get pageError(): string | null { return (this.po as any).error() as string | null; }
  get groups(): WoGroup[]        { return (this.po as any).data()?.groups ?? []; }
  get totalWo(): number          { return (this.po as any).data()?.totalWo ?? 0; }
  get totalPo(): number          { return (this.po as any).data()?.totalPo ?? 0; }
  get openCount(): number        { return (this.po as any).data()?.openCount ?? 0; }
  get releasedCount(): number    { return (this.po as any).data()?.releasedCount ?? 0; }
  get hiddenCount(): number      { return (this.po as any).data()?.hiddenCount ?? 0; }
  get showAll(): boolean         { return !!(this.po as any).showAll(); }

  toggleShowAll(): void {
    const svc = this.po as any;
    svc.showAll.set(!svc.showAll());
    svc.loadPage();
  }

  // Filters groups client-side by runID when navigating from the MRP Runs page
  filteredGroups = computed(() => {
    const rid = this.filterRunID().toLowerCase();
    if (!rid) return this.groups;
    return this.groups.filter((g: WoGroup) =>
      g.runID.toLowerCase().includes(rid)
    );
  });

  ngOnInit(): void {
    // Read ?runID= query param from MRP Runs page "View orders" button
    this.route.queryParams.subscribe(params => {
      if (params['runID']) {
        this.filterRunID.set(params['runID']);
        this.expandedIds.add(params['runID'].toLowerCase());
      }
    });

    (this.po as any).loadPage();
  }

  // Ignore clicks on the action buttons inside a row — only toggle on row body clicks
  toggleGroup(runID: string, e: MouseEvent): void {
    if ((e.target as HTMLElement).closest('.po-wo-actions')) return;
    if (this.expandedIds.has(runID)) {
      this.expandedIds.delete(runID);
    } else {
      this.expandedIds.add(runID);
    }
  }

  isExpanded(runID: string): boolean {
    return this.expandedIds.has(runID);
  }

  clearFilter(): void {
    this.filterRunID.set('');
  }

  onRefresh(): void {
    (this.po as any).loadPage();
  }

  // ── Status checks ─────────────────────────────────────────────

  isUpdating(planID: string): boolean {
    return this.updatingIds().has(planID);
  }

  // ── WO Release — confirmation required ───────────────────────

  /** Step 1: open confirmation modal */
  releaseWo(event: Event, group: WoGroup): void {
    event.stopPropagation();
    this.pendingGroup.set(group);
    this.releaseError.set('');
    this.showReleaseConfirm.set(true);
  }

  /** Step 2: user confirmed — call the API */
  confirmRelease(): void {
    const group = this.pendingGroup();
    if (!group || this.isUpdating(group.planID)) return;

    this.releaseError.set('');

    const ids = new Set(this.updatingIds());
    ids.add(group.planID);
    this.updatingIds.set(ids);

    (this.po as any).updateStatus(group.planID, 'Released', 1).subscribe({
      next: () => {
        const done = new Set(this.updatingIds());
        done.delete(group.planID);
        this.updatingIds.set(done);
        this.showReleaseConfirm.set(false);
        this.pendingGroup.set(null);
        this.toast.success(`Work Order for "${group.product}" released — Work Order created in Draft status`);
        (this.po as any).loadPage();
      },
      error: (err: any) => {
        const done = new Set(this.updatingIds());
        done.delete(group.planID);
        this.updatingIds.set(done);
        const msg = err?.error?.message
                 ?? err?.error?.title
                 ?? 'Release failed. The server may have rolled back Work Order creation automatically.';
        this.releaseError.set(msg);
      },
    });
  }

  /** Step 2 (cancel): user cancelled — close modal */
  cancelRelease(): void {
    const g = this.pendingGroup();
    if (g && this.isUpdating(g.planID)) return; // block close while in-flight
    this.showReleaseConfirm.set(false);
    this.pendingGroup.set(null);
    this.releaseError.set('');
  }

  // ── PO transitions (no confirmation needed) ───────────────────

  /** Release PO — Open → Released */
  releasePo(event: Event, po: PoRow): void {
    event.stopPropagation();
    this.updateStatus(po.planID, 'Released', po.priority, () => {
      this.toast.success('Purchase Order released');
      (this.po as any).loadPage();
    });
  }

  /** Complete PO — Released → Completed */
  completePo(event: Event, po: PoRow): void {
    event.stopPropagation();
    this.updateStatus(po.planID, 'Completed', po.priority, () => {
      this.toast.success('Purchase Order marked as completed');
      (this.po as any).loadPage();
    });
  }

  // ── Complete WO — Released → Completed ───────────────────────
  completeWo(event: Event, group: WoGroup): void {
    event.stopPropagation();
    this.updateStatus(group.planID, 'Completed', 1, () => {
      this.toast.success(`Work Order for "${group.product}" marked as completed.`);
      (this.po as any).loadPage();
    });
  }

  // ── WO kebab menu ─────────────────────────────────────────────
  readonly openWoMenuId = signal<string | null>(null);

  toggleWoMenu(planID: string, e: MouseEvent): void {
    e.stopPropagation();
    this.openWoMenuId.set(this.openWoMenuId() === planID ? null : planID);
  }

  // Close dropdown when user clicks anywhere outside
  @HostListener('document:click')
  onDocClick(): void { this.openWoMenuId.set(null); }

  // ── Cancel WO — cancels WO then all POs one by one ───────────
  readonly showCancelConfirm   = signal(false);
  readonly pendingCancelGroup  = signal<WoGroup | null>(null);
  readonly cancelError         = signal('');
  readonly cancellingIds       = signal(new Set<string>());

  // WO can only be cancelled if none of its POs are released or completed
  canCancelWo(group: WoGroup): boolean {
    return group.pos.every(p => {
      const s = p.status.toLowerCase();
      return s !== 'released' && s !== 'completed';
    });
  }

  isCancelling(planID: string): boolean {
    return this.cancellingIds().has(planID);
  }

  requestCancelWo(event: Event, group: WoGroup): void {
    event.stopPropagation();
    this.pendingCancelGroup.set(group);
    this.cancelError.set('');
    this.showCancelConfirm.set(true);
  }

  // Cancels the WO first, then fires individual cancel requests for each open PO
  confirmCancelWo(): void {
    const group = this.pendingCancelGroup();
    if (!group || this.isCancelling(group.planID)) return;

    this.cancelError.set('');
    const ids = new Set(this.cancellingIds());
    ids.add(group.planID);
    this.cancellingIds.set(ids);

    (this.po as any).updateStatus(group.planID, 'Cancelled', 1).subscribe({
      next: () => {
        const toCancel = group.pos.filter(
          p => p.status.toLowerCase() !== 'cancelled' && p.status.toLowerCase() !== 'completed'
        );
        if (toCancel.length === 0) {
          this.finishCancelWo(group);
          return;
        }
        // Cancel all remaining POs; wait for all to finish before updating UI
        let remaining = toCancel.length;
        let hadPoError = false;
        toCancel.forEach(p => {
          (this.po as any).updateStatus(p.planID, 'Cancelled', p.priority).subscribe({
            next: () => {
              remaining--;
              if (remaining === 0) this.finishCancelWo(group, hadPoError);
            },
            error: () => {
              hadPoError = true;
              remaining--;
              if (remaining === 0) this.finishCancelWo(group, hadPoError);
            },
          });
        });
      },
      error: (err: any) => {
        const done = new Set(this.cancellingIds());
        done.delete(group.planID);
        this.cancellingIds.set(done);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Cancel failed. Please try again.';
        this.cancelError.set(msg);
      },
    });
  }

  dismissCancelModal(): void {
    const g = this.pendingCancelGroup();
    if (g && this.isCancelling(g.planID)) return;
    this.showCancelConfirm.set(false);
    this.pendingCancelGroup.set(null);
    this.cancelError.set('');
  }

  private finishCancelWo(group: WoGroup, hadPoError = false): void {
    const done = new Set(this.cancellingIds());
    done.delete(group.planID);
    this.cancellingIds.set(done);
    this.showCancelConfirm.set(false);
    this.pendingCancelGroup.set(null);
    if (hadPoError) {
      this.toast.error('WO cancelled but some POs could not be cancelled automatically.');
    } else {
      this.toast.success(`Work Order for "${group.product}" and all POs cancelled.`);
    }
    (this.po as any).loadPage();
  }

  // Shared status-update helper — tracks in-flight planIDs and calls success callback on completion
  private updateStatus(
    planID:    string,
    status:    string,
    priority:  number,
    onSuccess: () => void
  ): void {
    const ids = new Set(this.updatingIds());
    ids.add(planID);
    this.updatingIds.set(ids);

    (this.po as any).updateStatus(planID, status, priority).subscribe({
      next: () => {
        const done = new Set(this.updatingIds());
        done.delete(planID);
        this.updatingIds.set(done);
        onSuccess();
      },
      error: () => {
        const done = new Set(this.updatingIds());
        done.delete(planID);
        this.updatingIds.set(done);
      },
    });
  }
}
