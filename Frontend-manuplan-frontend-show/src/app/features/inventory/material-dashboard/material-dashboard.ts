import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { Router }       from '@angular/router';
import { forkJoin }     from 'rxjs';
import { InventoryService, StockRow, MovementRow, CycleCountRow, InventorySummary, AlertRow } from '../inventory.service';
import { AuthService }  from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle,
  IconPackages, IconArrowsExchange, IconClipboardData, IconMapPin,
  IconAlertOctagon, IconCheck, IconTrash,
} from '@tabler/icons-angular';
import { KpiCard } from '../../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector:    'app-material-dashboard',
  standalone:  true,
  imports:     [CommonModule, TablerIconComponent, KpiCard, Card, TranslocoModule],
  templateUrl: './material-dashboard.html',
  styleUrl:    './material-dashboard.scss',
})
export class MaterialDashboard implements OnInit {
  private readonly svc        = inject(InventoryService); // provides all inventory data methods
  private readonly destroyRef = inject(DestroyRef);       // signals when this component is destroyed
  private readonly router     = inject(Router);           // for programmatic navigation
  private readonly toast      = inject(ToastService);     // shows success/error notification toasts
  readonly auth               = inject(AuthService);      // provides the current user and role

  readonly icons = {
    refresh:    IconRefresh,
    alert:      IconAlertTriangle,
    stock:      IconPackages,
    movements:  IconArrowsExchange,
    counts:     IconClipboardData,
    locations:  IconMapPin,
    warning:    IconAlertOctagon,
    check:      IconCheck,
    trash:      IconTrash,
  };

  /** Only Admin, Planner, Material can resolve/delete alerts */
  readonly canManageAlerts = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // safe navigation if null
    return r === 'admin' || r === 'planner' || r === 'material';
  });

  /** Track which alert IDs are currently being updated (disable buttons) */
  readonly busyAlertIds = signal(new Set<string>()); // set of IDs with in-flight HTTP requests

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── State ────────────────────────────────────────────────────
  readonly isLoading       = signal(true);                       // shows the loading spinner
  readonly errorMsg        = signal('');                         // non-empty means error banner is shown
  readonly summary         = signal<InventorySummary | null>(null); // KPI totals
  readonly recentMovements = signal<MovementRow[]>([]);          // last 6 movements
  readonly pendingCounts   = signal<CycleCountRow[]>([]);        // up to 5 unresolved cycle counts
  readonly lowStockItems   = signal<StockRow[]>([]);             // up to 5 low/zero stock items
  readonly activeAlerts    = signal<AlertRow[]>([]);             // up to 5 active stock alerts

  // ── Lifecycle ────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  // forkJoin loads all four data sets in parallel — dashboard is ready when all complete
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');

    forkJoin({
      stock:     this.svc.getStock(),
      movements: this.svc.getMovements(),
      counts:    this.svc.getCycleCounts(),
      alerts:    this.svc.getStockAlerts(),
    }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: ({ stock, movements, counts, alerts }) => {
        this.summary.set(this.svc.buildSummary(stock));
        this.recentMovements.set(
          [...movements]
            .sort((a, b) => b.timestamp.localeCompare(a.timestamp))
            .slice(0, 6)
        );
        this.pendingCounts.set(
          counts
            .filter(c => c.status.toLowerCase() === 'pending')
            .slice(0, 5)
        );
        // Low stock sorted ascending so most critical items appear first
        this.lowStockItems.set(
          stock
            .filter(s => s.qtyClass === 'qty-low' || s.qtyClass === 'qty-zero')
            .sort((a, b) => a.qty - b.qty)
            .slice(0, 5)
        );
        this.activeAlerts.set(
          [...alerts]
            .sort((a, b) => b.relativeTime.localeCompare(a.relativeTime))
            .slice(0, 5)
        );
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load inventory data. Check if the Inventory service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Navigation ────────────────────────────────────────────────
  goToStock()     { this.router.navigate(['/inventory']);    }
  goToMovements() { this.router.navigate(['/movements']);    }
  goToCounts()    { this.router.navigate(['/cycle-counts']); }
  goToLocations() { this.router.navigate(['/locations']);    }

  // ── Alert Actions ────────────────────────────────────────────
  isAlertBusy(id: string): boolean { return this.busyAlertIds().has(id); }

  // Immutable Set update — signals require a new reference to detect the change
  private setBusy(id: string, busy: boolean): void {
    const s = new Set(this.busyAlertIds());
    if (busy) s.add(id); else s.delete(id);
    this.busyAlertIds.set(s);
  }

  resolveAlert(alert: AlertRow): void {
    if (this.isAlertBusy(alert.alertID)) return;
    this.setBusy(alert.alertID, true);

    this.svc.resolveStockAlert(alert.alertID, alert.current).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`Alert ${alert.shortId} marked as resolved.`);
        // Remove from local list immediately — no full reload needed
        this.activeAlerts.update(list => list.filter(a => a.alertID !== alert.alertID));
        this.setBusy(alert.alertID, false);
      },
      error: () => {
        this.toast.error(`Failed to resolve alert ${alert.shortId}.`);
        this.setBusy(alert.alertID, false);
      },
    });
  }

  deleteAlert(alert: AlertRow): void {
    if (this.isAlertBusy(alert.alertID)) return;
    this.setBusy(alert.alertID, true);

    this.svc.deleteStockAlert(alert.alertID).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(`Alert ${alert.shortId} deleted.`);
        this.activeAlerts.update(list => list.filter(a => a.alertID !== alert.alertID));
        this.setBusy(alert.alertID, false);
      },
      error: () => {
        this.toast.error(`Failed to delete alert ${alert.shortId}.`);
        this.setBusy(alert.alertID, false);
      },
    });
  }

  // ── Helpers ──────────────────────────────────────────────────
  reasonVariantClass(variant: string): string { return `r-${variant}`; } // maps to a CSS class like r-success
  qtyClass(row: StockRow): string             { return row.qtyClass; }   // passes qty-ok/qty-low/qty-zero to template
}
