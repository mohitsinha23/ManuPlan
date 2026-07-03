import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { Router }       from '@angular/router';
import {
  InventoryService, StockRow, InventorySummary,
} from '../inventory.service';
import {
  TablerIconComponent,
  IconPackage, IconRefresh, IconAlertTriangle,
  IconSearch, IconMapPin, IconArrowsExchange,
} from '@tabler/icons-angular';
import { Card } from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

// Union type limits the location filter to known values only
type LocFilter = 'All' | 'Raw Material Store' | 'Component Store' | 'FG Warehouse' | 'QA Hold';

@Component({
  selector:    'app-inventory-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, TranslocoModule],
  templateUrl: './inventory-page.html',
  styleUrl:    './inventory-page.scss',
})
export class InventoryPage implements OnInit {
  private readonly svc        = inject(InventoryService); // provides stock data and helpers
  private readonly destroyRef = inject(DestroyRef);       // signals when this component is destroyed
  private readonly router     = inject(Router);           // for programmatic navigation

  readonly icons = {
    pkg:      IconPackage,
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    search:   IconSearch,
    location: IconMapPin,
    moves:    IconArrowsExchange,
  };

  readonly locFilters: LocFilter[] = [
    'All', 'Raw Material Store', 'Component Store', 'FG Warehouse', 'QA Hold',
  ];

  /** Loose match — handles backend naming variants like "Raw Materials Store" (plural)
   *  vs the canonical "Raw Material Store". Mirrors the backend's "contains" convention
   *  documented in shared/constants/common.constants.ts. */
  private locMatches(locName: string, filter: LocFilter): boolean {
    if (filter === 'All') return true;
    const n = (locName ?? '').toLowerCase();
    switch (filter) {
      case 'Raw Material Store': return n.includes('raw');
      case 'Component Store':    return n.includes('component');
      case 'FG Warehouse':       return n.includes('fg') || n.includes('finished');
      case 'QA Hold':            return n.includes('qa') || n.includes('hold');
    }
  }

  // ── State ────────────────────────────────────────────────────
  readonly allRows     = signal<StockRow[]>([]); // full unfiltered stock list from the server
  readonly isLoading   = signal(true);           // shows the loading spinner
  readonly errorMsg    = signal('');             // non-empty string means an error banner is shown
  readonly search      = signal('');             // text typed in the search box
  readonly locFilter   = signal<LocFilter>('All'); // currently selected location tab
  readonly currentPage = signal(1);              // 1-based page index
  readonly pageSize    = 20;                     // rows per page (not reactive — fixed)

  // ── Computed ─────────────────────────────────────────────────
  // filtered re-computes reactively whenever search or locFilter changes
  readonly filtered = computed<StockRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const l = this.locFilter();
    return this.allRows().filter(row => {
      if (!this.locMatches(row.locationName, l)) return false;
      if (q && !`${row.productID} ${row.shortPid} ${row.lotNumber} ${row.locationName}`
               .toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize))
  );

  // paged slices filtered results into pages of pageSize rows
  readonly paged = computed<StockRow[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    return this.filtered().slice(start, start + this.pageSize);
  });

  // summary KPIs re-compute from the full unfiltered list so counts stay consistent
  readonly summary = computed<InventorySummary>(() =>
    this.svc.buildSummary(this.allRows())
  );

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getStock().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
        this.currentPage.set(1); // reset to first page after fresh data
      },
      error: () => {
        this.errorMsg.set('Failed to load stock data. Check if the Inventory service is running.');
        this.isLoading.set(false);
      },
    });
  }

  resetFilters(): void {
    this.search.set('');
    this.locFilter.set('All');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  goToMovements(): void { this.router.navigate(['/movements']); }
  goToLocations(): void { this.router.navigate(['/locations']); }

  // Returns a CSS class that colour-codes the location type badge
  locTypeClass(name: string): string {
    const lc = (name ?? '').toLowerCase();
    if (lc.includes('raw'))       return 'type-raw';
    if (lc.includes('component')) return 'type-comp';
    if (lc.includes('fg') || lc.includes('finished')) return 'type-fg';
    if (lc.includes('qa') || lc.includes('hold'))     return 'type-qa';
    if (lc.includes('scrap'))     return 'type-scrap';
    return 'type-raw';
  }

  // trackByItem helps Angular re-use DOM nodes instead of re-rendering the whole list
  trackByItem(_: number, row: StockRow): string { return String(row.itemID); }
}
