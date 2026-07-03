import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { IamService, UserRow, AuditEntry } from '../../core/services/iam.service';
import {
  TablerIconComponent,
  IconUsers, IconHeartbeat, IconHistory, IconShieldX,
  IconDownload, IconActivity,
} from '@tabler/icons-angular';
import { KpiCard } from '../../shared/components/kpi-card/kpi-card';
import { Card }    from '../../shared/components/card/card';
import { TranslocoModule } from '@jsverse/transloco';
export type { AuditEntry };

// Shape for a single system health row shown in the health table
interface HealthRow {
  nameKey:   string;
  statusKey: string;
  latency:   string;
  color:     'green' | 'yellow' | 'red';
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.scss',
 imports: [CommonModule, DatePipe, TablerIconComponent, KpiCard, Card, TranslocoModule],
})
export class AdminDashboard implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly iam        = inject(IamService);        // user & audit data API
  private readonly destroyRef = inject(DestroyRef);        // used to cancel subscriptions on destroy
  private readonly router     = inject(Router);            // navigation to /users, /audit-log
  readonly auth               = inject(AuthService);       // current logged-in user info

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    users:    IconUsers,
    health:   IconHeartbeat,
    history:  IconHistory,
    shield:   IconShieldX,
    download: IconDownload,
    activity: IconActivity,
  };

  // ── Data signals ──────────────────────────────────────────────────────────
  readonly users        = signal<UserRow[]>([]);       // full user list from API
  readonly auditEvents  = signal<AuditEntry[]>([]);    // recent audit entries (max 4)
  readonly isLoading    = signal(true);
  readonly auditLoading = signal(true);

  // ── KPI signals ───────────────────────────────────────────────────────────
  readonly totalUsers    = signal(0);
  readonly activeUsers   = signal(0);
  readonly auditCount24h = signal(0);  // audit events in the last 24 hours
  readonly loginEvents   = signal(0);  // login events in the last 24 hours

  
  readonly systemHealth: HealthRow[] = [
    { nameKey: 'dashboard.systemHealth.db',          statusKey: 'dashboard.systemHealth.healthy',  latency: '4ms',   color: 'green'  },
    { nameKey: 'dashboard.systemHealth.redis',       statusKey: 'dashboard.systemHealth.healthy',  latency: '1ms',   color: 'green'  },
    { nameKey: 'dashboard.systemHealth.msgBus',      statusKey: 'dashboard.systemHealth.healthy',  latency: '',      color: 'green'  },
    { nameKey: 'dashboard.systemHealth.objectStore', statusKey: 'dashboard.systemHealth.degraded', latency: '120ms', color: 'yellow' },
  ];

  // Time-based greeting key resolved at render time
  readonly greetingKey = computed(() => {
    const hour = new Date().getHours();
    if (hour < 12) return 'dashboard.greetMorning';
    if (hour < 17) return 'dashboard.greetAfternoon';
    return 'dashboard.greetEvening';
  });

  readonly today = new Date().toLocaleDateString('en-US', {
    weekday: 'long', day: 'numeric', month: 'long', year: 'numeric',
  }).toUpperCase();

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetchUsers();
    this.fetchAuditLog();
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  private fetchUsers(): void {
    this.isLoading.set(true);
    this.iam.getUsers().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: data => {
        this.users.set(data);
        this.totalUsers.set(data.length);
        this.activeUsers.set(data.filter(u => u.status === 'Active').length);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false),
    });
  }

  private fetchAuditLog(): void {
    this.auditLoading.set(true);
    this.iam.getAuditLogs().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: all => {
        // Show only the 4 most recent events on the dashboard summary
        this.auditEvents.set(all.slice(0, 4));
        const since24h = Date.now() - 24 * 60 * 60 * 1000;
        this.auditCount24h.set(
          all.filter(e => new Date(e.timestamp).getTime() > since24h).length
        );
        this.loginEvents.set(
          all.filter(e => e.action === 'Login' && new Date(e.timestamp).getTime() > since24h).length
        );
        this.auditLoading.set(false);
      },
      error: () => this.auditLoading.set(false),
    });
  }

  // ── Navigation ────────────────────────────────────────────────────────────
  goToUsers()    { this.router.navigate(['/users']); }
  goToAuditLog() { this.router.navigate(['/audit-log']); }

  // Delegate display helpers to IamService so color/time logic stays in one place
  actionColor(action: string)      { return this.iam.actionColor(action); }
  formatRelativeTime(ts: string)   { return this.iam.formatRelativeTime(ts); }
}
