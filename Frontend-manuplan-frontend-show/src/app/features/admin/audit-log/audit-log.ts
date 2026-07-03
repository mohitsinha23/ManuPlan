import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { IamService, AuditEntry } from '../../../core/services/iam.service';
import {
  TablerIconComponent,
  IconHistory, IconSearch, IconRefresh, IconCalendar,
  IconFilter, IconActivity,
} from '@tabler/icons-angular';
import { Card } from '../../../shared/components/card/card';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
export type { AuditEntry };

// Allowed values for the date range filter
type DateRange = 'all' | '24h' | '7d' | '30d';

@Component({
  selector: 'app-audit-log',
  standalone: true,
  templateUrl: './audit-log.html',
  styleUrl: './audit-log.scss',
  imports: [CommonModule, DatePipe, FormsModule, TablerIconComponent, Card, TranslocoModule],
})
export class AuditLog implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly iam        = inject(IamService);        // audit log data API
  private readonly destroyRef = inject(DestroyRef);        // used to cancel subscriptions on destroy
  readonly auth               = inject(AuthService);       // current user
  private readonly transloco  = inject(TranslocoService);  // i18n string translator

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    history: IconHistory, search: IconSearch, refresh: IconRefresh,
    calendar: IconCalendar, filter: IconFilter, activity: IconActivity,
  };

  // ── Data signals ──────────────────────────────────────────────────────────
  readonly events    = signal<AuditEntry[]>([]);  // full list of audit events
  readonly isLoading = signal(true);
  readonly errorMsg  = signal('');

  // ── Filter signals ────────────────────────────────────────────────────────
  readonly search         = signal('');
  readonly actionFilter   = signal<string>('All');
  readonly resourceFilter = signal<string>('All');
  readonly dateRange      = signal<DateRange>('all');
  readonly pageSize       = signal(25);
  readonly currentPage    = signal(1);

  // Label/value pairs for the date range dropdown
  readonly dateRanges: { value: DateRange; labelKey: string }[] = [
    { value: 'all', labelKey: 'auditLog.rangeAll' },
    { value: '24h', labelKey: 'auditLog.range24h' },
    { value: '7d',  labelKey: 'auditLog.range7d'  },
    { value: '30d', labelKey: 'auditLog.range30d' },
  ];

  // Build filter options dynamically from the loaded data — no hardcoded action list
  readonly actionOptions = computed<string[]>(() => {
    const set = new Set<string>(['All']);
    this.events().forEach(e => set.add(e.action));
    return Array.from(set);
  });

  readonly resourceOptions = computed<string[]>(() => {
    const set = new Set<string>(['All']);
    this.events().forEach(e => e.resourceType && set.add(e.resourceType));
    return Array.from(set);
  });

  // Filtered & sorted — newest first
  readonly filtered = computed<AuditEntry[]>(() => {
    const q  = this.search().toLowerCase().trim();
    const a  = this.actionFilter();
    const r  = this.resourceFilter();
    const dr = this.dateRange();

    // Convert the selected date range to an epoch cutoff; 0 means no cutoff
    const cutoff =
      dr === '24h' ? Date.now() - 24 * 3600 * 1000 :
      dr === '7d'  ? Date.now() - 7  * 24 * 3600 * 1000 :
      dr === '30d' ? Date.now() - 30 * 24 * 3600 * 1000 :
      0;

    return this.events()
      .filter(e => {
        if (a !== 'All' && e.action !== a)        return false;
        if (r !== 'All' && e.resourceType !== r) return false;
        if (cutoff && new Date(e.timestamp).getTime() < cutoff) return false;
        if (q) {
          const hay = `${e.resourceType} ${e.resourceID} ${e.userId ?? ''} ${e.action}`.toLowerCase();
          if (!hay.includes(q)) return false;
        }
        return true;
      })
      .sort((a, b) => new Date(b.timestamp).getTime() - new Date(a.timestamp).getTime());
  });

  // ── Pagination ────────────────────────────────────────────────────────────
  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / this.pageSize()))
  );

  // Slice the filtered list to the current page window
  readonly paged = computed<AuditEntry[]>(() => {
    const start = (this.currentPage() - 1) * this.pageSize();
    return this.filtered().slice(start, start + this.pageSize());
  });

  readonly totalCount = computed(() => this.events().length);    // total loaded events
  readonly shownCount = computed(() => this.filtered().length);  // events after filtering

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.iam.getAuditLogs().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: data => {
        this.events.set(data);
        this.isLoading.set(false);
        this.currentPage.set(1);
      },
      error: () => {
        this.errorMsg.set(this.transloco.translate('auditLog.loadError'));
        this.isLoading.set(false);
      },
    });
  }

  // ── Actions ───────────────────────────────────────────────────────────────
  resetFilters(): void {
    this.search.set('');
    this.actionFilter.set('All');
    this.resourceFilter.set('All');
    this.dateRange.set('all');
    this.currentPage.set(1);
  }

  prevPage(): void { if (this.currentPage() > 1) this.currentPage.update(p => p - 1); }
  nextPage(): void { if (this.currentPage() < this.totalPages()) this.currentPage.update(p => p + 1); }

  // Delegate display helpers to IamService so badge color/time logic stays in one place
  actionColor(action: string)      { return this.iam.actionColor(action); }
  formatRelativeTime(ts: string)   { return this.iam.formatRelativeTime(ts); }
  prettifyDetails(json: string)    { return this.iam.prettifyDetails(json); }
}
