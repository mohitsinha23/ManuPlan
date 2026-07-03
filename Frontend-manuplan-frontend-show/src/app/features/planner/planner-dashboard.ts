import {
  Component, inject, ViewChildren, QueryList,
  AfterViewInit, OnInit, effect, signal
} from '@angular/core';
import { HttpClient }       from '@angular/common/http';
import { Router }           from '@angular/router';
import { AuthService }      from '../../core/auth/auth.service';
import { PlannerService }   from './planner.service';
import { KpiCard }          from '../../shared/components/kpi-card/kpi-card';
import { Card }             from '../../shared/components/card/card';
import { ProgressBar }      from '../../shared/components/progress-bar/progress-bar';
import { Pill }             from '../../shared/components/pill/pill';
import { MrpModal }         from './mrp-modal/mrp-modal';
import { environment }      from '../../../environments/environment';
import {
  IconCalendarTime, IconAlertTriangle, IconListCheck,
  IconTrendingDown, IconSettings, IconBolt,
  IconDownload, IconPlayerPlay, IconChevronDown,
  IconChevronRight, IconPackage,
  IconClock, IconSend, IconCheck, IconX,
  IconRocket,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector:    'app-planner-dashboard',
  standalone:  true,
  imports:     [KpiCard, Card, ProgressBar, Pill, TablerIconComponent, MrpModal, TranslocoModule],
  templateUrl: './planner-dashboard.html',
  styleUrl:    './planner-dashboard.scss',
})
export class PlannerDashboard implements OnInit, AfterViewInit {

  readonly auth    = inject(AuthService);   // inject provides current user + role
  readonly planner = inject(PlannerService); // inject provides dashboard data signals
  readonly router  = inject(Router);         // inject provides navigation helper
  private  readonly http = inject(HttpClient); // inject provides HTTP client for release PUT

  // KPI strip icons
  readonly iconMps          = IconCalendarTime;
  readonly iconException    = IconAlertTriangle;
  readonly iconOrders       = IconListCheck;
  readonly iconReorder      = IconTrendingDown;

  // Header / card icons
  readonly iconSettings     = IconSettings;
  readonly iconBolt         = IconBolt;
  readonly iconDownload     = IconDownload;
  readonly iconPlay         = IconPlayerPlay;

  // Table icons
  readonly iconChevronDown  = IconChevronDown;
  readonly iconChevronRight = IconChevronRight;
  readonly iconPackage      = IconPackage;
  readonly iconRocket       = IconRocket;

  // PO Status pill icons
  readonly iconClock        = IconClock;
  readonly iconSend         = IconSend;
  readonly iconCheck        = IconCheck;
  readonly iconX            = IconX;

  expandedRows           = new Set<string>(); // planIDs of currently expanded table rows
  readonly showMrpModal  = signal(false);     // controls MRP trigger modal visibility

  // ── Release WO state ─────────────────────────────────────────
  // Tracks which planIDs are mid-release PUT — disables button
  // and shows spinner while request is in flight.
  readonly releasingIds  = signal(new Set<string>());

  @ViewChildren(ProgressBar) bars!: QueryList<ProgressBar>;

  constructor() {
    // Re-animate progress bars whenever the data signal changes
    effect(() => {
      const d = this.planner.data();
      if (d && this.bars) {
        queueMicrotask(() => this.bars.forEach(b => b.playAnimation()));
      }
    });
  }

  get firstName(): string {
    return this.auth.user()?.name?.split(' ')[0] ?? 'Planner'; // safe navigation if null; fallback if null
  }

  // Time-aware greeting for the dashboard header
  get greeting(): string {
    const hour = new Date().getHours();
    if (hour < 12) return 'dashboard.greetMorning';
    if (hour < 17) return 'dashboard.greetAfternoon';
    return 'dashboard.greetEvening';
  }

  get todayLabel(): string {
    return new Date().toLocaleDateString('en-US', {
      weekday: 'long', day: 'numeric', month: 'long', year: 'numeric'
    }).toUpperCase().replace(',', ' ·');
  }

  ngOnInit(): void {
    this.expandedRows.clear();
    this.planner.loadDashboard();
  }

  // Re-animate bars when QueryList is populated after view init
  ngAfterViewInit(): void {
    this.bars.changes.subscribe(() =>
      this.bars.forEach(b => b.playAnimation())
    );
  }

  // Expand row and lazy-load its BOM lines on first open
  toggleRow(planID: string): void {
    if (this.expandedRows.has(planID)) {
      this.expandedRows.delete(planID);
    } else {
      this.expandedRows.add(planID);
      this.planner.loadBomForRow(planID);
    }
  }

  isExpanded(planID: string): boolean {
    return this.expandedRows.has(planID);
  }

  // Returns true only when readiness is 100% — the only case
  // where the Release button is shown.
  canRelease(readinessVariant: string): boolean {
    return readinessVariant === 'ready';
  }

  // Returns true while the PUT for this PlannedOrder is in flight.
  isReleasing(planID: string): boolean {
    return this.releasingIds().has(planID);
  }

  // Release PlannedOrder — calls PUT /planning/PlannedOrder/UpdateStatus/{planID}
  // Confirmed from Swagger: endpoint takes planID (not woid), body = { status, priority }
  // Only callable on rows where canRelease() === true (readinessVariant === 'ready').
  onRelease(event: Event, planID: string, woid: string): void {
    event.stopPropagation();

    if (this.isReleasing(planID)) return;

    const ids = new Set(this.releasingIds());
    ids.add(planID);
    this.releasingIds.set(ids);

    this.http
      .put(
        `${environment.api.planning}/PlannedOrder/UpdateStatus/${planID}`,
        { status: 'Released', priority: 1 }
      )
      .subscribe({
        next: () => {
          const done = new Set(this.releasingIds());
          done.delete(planID);
          this.releasingIds.set(done);
          this.expandedRows.delete(planID);
          // Reload so the row re-appears with 'Released' status
          this.planner.loadDashboard();
        },
        error: err => {
          console.error('[PlannerDashboard] Release failed:', err);
          const done = new Set(this.releasingIds());
          done.delete(planID);
          this.releasingIds.set(done);
        },
      });
  }

  // Navigate to the relevant detail page when a KPI card is clicked
  onKpiClick(kpi: 'mps' | 'exceptions' | 'orders'): void {
    const routes: Record<string, string> = {
      mps:        '/mps',
      exceptions: '/mrp-runs',
      orders:     '/planned-orders',
    };
    this.router.navigate([routes[kpi]]);
  }

  onTriggerMrp(): void {
    this.showMrpModal.set(true);
  }

  onMrpSuccess(): void {
    this.expandedRows.clear();
    this.planner.loadDashboard();
  }

  onRefresh(): void {
    this.expandedRows.clear();
    this.planner.loadPlannedOrders();
  }

  // Generates a CSV from the current order rows and triggers a browser download
  onExport(): void {
    const rows = this.planner.data()?.orderRows ?? [];
    if (rows.length === 0) return;

    const headers = ['Order ID', 'Product', 'Qty', 'Required Date', 'Status'];
    const csvRows = rows.map(r =>
      [r.id, r.product, r.qty, r.date, r.status].join(',')
    );
    const csv  = [headers.join(','), ...csvRows].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url  = URL.createObjectURL(blob);
    const a    = document.createElement('a');
    a.href     = url;
    a.download = `planned-orders-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }
}
