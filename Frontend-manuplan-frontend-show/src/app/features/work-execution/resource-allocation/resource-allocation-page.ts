import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ResourceAllocationService, ResourceAllocationData, ResourceRow, LoadStatus } from './resource-allocation.service';
import {
  TablerIconComponent,
  IconBuilding, IconRefresh, IconAlertTriangle,
  IconSearch, IconChartBar,
} from '@tabler/icons-angular';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../../shared/components/card/card';
import { Pill }    from '../../../shared/components/pill/pill';
import { TranslocoModule } from '@jsverse/transloco';

type StatusFilter   = 'All' | 'Active' | 'Inactive' | 'UnderMaintenance';
// LoadFilter maps to the LoadStatus computed by ResourceAllocationService
type LoadFilter     = 'All' | 'overloaded' | 'optimal' | 'idle' | 'offline';

@Component({
  selector: 'app-resource-allocation-page',
  standalone: true,
  templateUrl: './resource-allocation-page.html',
  styleUrl: './resource-allocation-page.scss',
  imports: [CommonModule, FormsModule, TablerIconComponent, KpiCard, Card, Pill, TranslocoModule],
})
export class ResourceAllocationPage implements OnInit {
  // ── Injected services ────────────────────────────────────────
  private readonly svc        = inject(ResourceAllocationService); // combines WC + WO data into view model
  private readonly destroyRef = inject(DestroyRef);                // triggers cleanup on destroy

  readonly icons = {
    building: IconBuilding,
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    search:   IconSearch,
    chart:    IconChartBar,
  };

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All',              label: 'All Statuses'      },
    { value: 'Active',           label: 'Active'            },
    { value: 'Inactive',         label: 'Inactive'          },
    { value: 'UnderMaintenance', label: 'Under Maintenance' },
  ];

  readonly loadOptions: { value: LoadFilter; label: string }[] = [
    { value: 'All',        label: 'All Load Levels' },
    { value: 'overloaded', label: 'Overloaded'      },
    { value: 'optimal',    label: 'Optimal'         },
    { value: 'idle',       label: 'Idle'            },
    { value: 'offline',    label: 'Offline'         },
  ];

  // ── State ───────────────────────────────────────────────────
  readonly allRows      = signal<ResourceRow[]>([]);           // full unfiltered list from service
  readonly isLoading    = signal(true);                        // shows spinner while fetching
  readonly errorMsg     = signal('');                          // displayed if fetch fails
  readonly search       = signal('');                          // text filter bound to search input
  readonly statusFilter = signal<StatusFilter>('All');         // status dropdown selection
  readonly loadFilter   = signal<LoadFilter>('All');           // load level dropdown selection

  // KPI counters populated from ResourceAllocationData
  readonly totalCenters   = signal(0);
  readonly activeCenters  = signal(0);
  readonly offlineCenters = signal(0);
  readonly totalActiveOps = signal(0);

  // ── Computed ────────────────────────────────────────────────
  readonly filtered = computed<ResourceRow[]>(() => {
    const q  = this.search().toLowerCase().trim();
    const sf = this.statusFilter();
    const lf = this.loadFilter();
    return this.allRows().filter(row => {
      if (sf !== 'All' && row.status !== sf) return false;
      if (lf !== 'All' && row.loadStatus !== lf) return false;
      if (q && !`${row.name} ${row.location} ${row.type} ${row.wcIDShort}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  readonly shownCount = computed(() => this.filtered().length);

  // ── Lifecycle ───────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');

    this.svc.load().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: (data: ResourceAllocationData) => {
        this.allRows.set(data.rows);
        this.totalCenters.set(data.kpis.totalCenters);
        this.activeCenters.set(data.kpis.activeCenters);
        this.offlineCenters.set(data.kpis.offlineCenters);
        this.totalActiveOps.set(data.kpis.totalActiveOps);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load resource data. Check if Capacity and WorkExecution services are running.');
        this.isLoading.set(false);
      },
    });
  }

  resetFilters(): void {
    this.search.set('');
    this.statusFilter.set('All');
    this.loadFilter.set('All');
  }

  // Maps LoadStatus enum values to display labels for the table
  loadStatusLabel(s: LoadStatus): string {
    const map: Record<LoadStatus, string> = {
      overloaded: 'Overloaded',
      optimal:    'Optimal',
      idle:       'Idle',
      offline:    'Offline',
    };
    return map[s];
  }

  trackByWcId(_: number, row: ResourceRow): string { return row.wcID; }
}
