import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop'; // auto-unsubscribe when component dies
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import {
  InventoryService, MovementRow, LocationRow, PoReceiptDto, ProductDropdownDto,
} from '../inventory.service';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch,
  IconArrowsExchange, IconPlus, IconPackage,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// allowed values for the reason filter dropdown
type ReasonFilter = 'All' | 'WOIssue' | 'WOReturn' | 'Transfer' | 'Adjustment' | 'GoodsReceipt' | 'QualityHold';

// shape of the PO receipt form fields
interface PoForm {
  productID:    string;
  quantity:     number | null;
  lotBatch:     string;
  supplierName: string;
}

@Component({
  selector:    'app-movements-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './movements-page.html',
  styleUrl:    './movements-page.scss',
})
export class MovementsPage implements OnInit {
  // ── Services ─────────────────────────────────────────────────
  private readonly svc        = inject(InventoryService); // API calls
  private readonly destroyRef = inject(DestroyRef);       // cleanup reference
  private readonly toast      = inject(ToastService);     // success/error toasts
  readonly auth               = inject(AuthService);      // current user + role

  // ── Icons ─────────────────────────────────────────────────────
  readonly icons = {
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    search:   IconSearch,
    moves:    IconArrowsExchange,
    plus:     IconPlus,
    pkg:      IconPackage,
  };

  // all possible filter chip values shown above the table
  readonly reasonFilters: ReasonFilter[] = [
    'All', 'GoodsReceipt', 'WOIssue', 'WOReturn',
    'Transfer', 'Adjustment', 'QualityHold',
  ];

  // maps API reason codes → display labels for the filter chips
  readonly reasonLabels: Record<ReasonFilter, string> = {
    All:          'All',
    GoodsReceipt: 'PO Receipt',
    WOIssue:      'WO Issue',
    WOReturn:     'WO Return',
    Transfer:     'Transfer',
    Adjustment:   'Adjustment',
    QualityHold:  'Quality Hold',
  };

  // ── State ────────────────────────────────────────────────────
  readonly allRows       = signal<MovementRow[]>([]); // raw data from API
  readonly locations     = signal<LocationRow[]>([]); // warehouse locations list
  readonly isLoading     = signal(true);              // spinner visibility
  readonly errorMsg      = signal('');                // page-level error
  readonly search        = signal('');                // search box text
  readonly reasonFilter  = signal<ReasonFilter>('All'); // active filter chip
  readonly currentPage   = signal(1);                 // current pagination page
  readonly pageSize      = 25;                        // rows per page (fixed)

  // ── PO Receipt Modal state ────────────────────────────────────
  readonly showPoModal         = signal(false);
  readonly isSubmitting        = signal(false);          // disables submit button while saving
  readonly poForm              = signal<PoForm>(this.emptyPoForm());
  readonly poError             = signal('');             // inline error inside modal
  readonly rawMaterials        = signal<ProductDropdownDto[]>([]); // product dropdown options
  readonly productDropdownLoaded = signal(false);        // prevents refetching on every open

  // ── Computed ─────────────────────────────────────────────────

  // rows after applying search text + reason filter
  readonly filtered = computed<MovementRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const r = this.reasonFilter();
    return this.allRows().filter(row => {
      if (r !== 'All' && row.reason !== r) return false; // reason chip filter
      if (q && !`${row.productID} ${row.shortPid} ${row.referenceID} ${row.reasonLabel}`
               .toLowerCase().includes(q)) return false; // search across key columns
      return true;
    });
  });

  // total page count based on filtered results
  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize))
  );

  // slice of filtered rows for the current page
  readonly paged = computed<MovementRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    return this.filtered().slice(start, start + this.pageSize);
  });

  // only Material / Admin / Supervisor can log incoming stock
  readonly canRecordReceipt = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'material' || r === 'supervisor';
  });

  // roles allowed to lift a quality hold
  readonly canReleaseHold = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'supervisor' || r === 'material' || r === 'quality';
  });

  readonly releasingId = signal<string | null>(null); // ID of hold currently being released

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    this.loadLocations();
  }

  // ── Data Loading ──────────────────────────────────────────────

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getMovements().pipe(
      takeUntilDestroyed(this.destroyRef) // stop listening if component is removed
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
        this.currentPage.set(1); // reset to first page on reload
      },
      error: () => {
        this.errorMsg.set('Failed to load movements. Check if the Inventory service is running.');
        this.isLoading.set(false);
      },
    });
  }

  private loadLocations(): void {
    this.svc.getLocations().pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: locs => this.locations.set(locs),
    });
  }

  // ── Filters & Pagination ──────────────────────────────────────

  resetFilters(): void {
    this.search.set('');
    this.reasonFilter.set('All');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  // ── PO Receipt Modal ──────────────────────────────────────────

  private loadRawMaterials(): void {
    if (this.productDropdownLoaded()) return; // skip if already fetched once

    this.svc.getRawMaterials().pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: materials => {
        this.rawMaterials.set(materials);
        this.productDropdownLoaded.set(true);
      },
      error: () => {
        this.poError.set('Failed to load product list. Please try again.');
        this.productDropdownLoaded.set(true); // allow retry on next open
      },
    });
  }

  openPoModal(): void {
    this.poForm.set(this.emptyPoForm()); // clear previous values
    this.poError.set('');
    this.loadRawMaterials();
    this.showPoModal.set(true);
  }

  closePoModal(): void {
    if (this.isSubmitting()) return; // block close while save is in progress
    this.showPoModal.set(false);
  }

  isPoFormValid(): boolean {
    const f = this.poForm();
    return !!(f.productID.trim() && f.lotBatch.trim() && f.quantity && f.quantity > 0); // !! converts to boolean
  }

  submitPoReceipt(): void {
    if (!this.isPoFormValid() || this.isSubmitting()) return;

    const userId = this.auth.user()?.userId;
    if (!userId) {
      this.poError.set('User session is invalid — please re-login.');
      return;
    }

    const f = this.poForm();
    const dto: PoReceiptDto = {
      productID:     f.productID.trim(),
      quantity:      f.quantity!,         // ! = safe here, already validated above
      lotBatch:      f.lotBatch.trim(),
      performedByFK: userId,
      supplierName:  f.supplierName.trim() || undefined, // omit if blank
    };

    this.isSubmitting.set(true);
    this.poError.set('');

    this.svc.recordPoReceipt(dto).pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.showPoModal.set(false);
        this.toast.success('PO Receipt recorded — stock updated in Raw Material Store');
        this.fetch(); // reload table to show new row
      },
      error: (err: any) => {
        this.isSubmitting.set(false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to record PO receipt'; // try multiple error shapes
        this.poError.set(msg);
      },
    });
  }

  // blank form used when opening modal fresh
  private emptyPoForm(): PoForm {
    return {
      productID:    '',
      quantity:     null,
      lotBatch:     '',
      supplierName: '',
    };
  }

  // ── Release Quality Hold ──────────────────────────────────────

  // show release button only on active (not yet reversed) quality hold rows
  canReleaseRow(row: MovementRow): boolean {
    return this.canReleaseHold()
        && row.reason === 'QualityHold'
        && !row.isReversed;
  }

  releaseHold(row: MovementRow): void {
    if (this.releasingId()) return; // block if another release is already in progress
    const ok = confirm(
      `Release quality hold on lot "${row.lotBatch}"?\n` +
      `This reverses the hold movement and frees the lot.`
    );
    if (!ok) return;

    this.releasingId.set(row.movementID); // mark this row as releasing
    this.svc.reverseMovement(row.movementID).pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: () => {
        this.releasingId.set(null);
        this.toast.success(`Quality hold released for lot ${row.lotBatch}`);
        this.fetch(); // reload to reflect reversed status
      },
      error: (err: any) => {
        this.releasingId.set(null);
        const msg = err?.error?.detail ?? err?.error?.message ?? err?.error?.title
                    ?? 'Failed to release hold. Ensure the Inventory service is running.'; // try multiple error shapes
        this.toast.error(msg);
      },
    });
  }

  // ── Helpers ──────────────────────────────────────────────────

  // returns CSS class like "r-WOIssue" for color-coding reason badges
  reasonVariantClass(variant: string): string {
    return `r-${variant}`;
  }

  trackByMv(_: number, row: MovementRow): string { return row.movementID; } // helps Angular re-use DOM rows instead of rebuilding
}
