import { Component, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import {
  TablerIconComponent,
  IconSettings, IconShieldLock, IconHistory, IconInfoCircle,
  IconAlertTriangle, IconTrash, IconLogout, IconCheck,
  IconPalette, IconClock, IconKey,
} from '@tabler/icons-angular';
import { ThemeService } from '../../../core/theme/theme.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { Card } from '../../../shared/components/card/card';
import { environment } from '../../../../environments/environment';
import { ConfirmService } from '../../../core/confirm/confirm.service';
import { TranslocoModule } from '@jsverse/transloco';
import { APP_VERSION, ANGULAR_MAJOR, BOOTSTRAP_MAJOR } from '../../../shared/constants/common.constants';

// Simple label/value pair used for read-only info tables
interface SettingRow {
  label: string;
  value: string;
  mono?: boolean;   // true = render value in monospace font
}

@Component({
  selector: 'app-settings',
  standalone: true,
  templateUrl: './settings.html',
  styleUrl: './settings.scss',
  imports: [CommonModule, TablerIconComponent, Card, TranslocoModule],
})
export class Settings {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly router  = inject(Router);           // navigation after sign-out
  readonly themes          = inject(ThemeService);     // light/dark theme toggle
  readonly auth            = inject(AuthService);      // session management
  readonly toast           = inject(ToastService);     // in-app notification toasts
  private readonly confirm = inject(ConfirmService);   // modal confirmation dialogs

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    settings:  IconSettings,
    shield:    IconShieldLock,
    history:   IconHistory,
    info:      IconInfoCircle,
    alert:     IconAlertTriangle,
    trash:     IconTrash,
    logout:    IconLogout,
    check:     IconCheck,
    palette:   IconPalette,
    clock:     IconClock,
    key:       IconKey,
  };

  // Compact layout toggle (saved to localStorage)
  readonly compactLayout = signal(localStorage.getItem('manuplan.compact') === 'true');

  // ── Security policy (read-only display) ──────────────────────────────────
  readonly security: SettingRow[] = [
    { label: 'Password minimum length', value: '8 characters' },
    { label: 'Password complexity',     value: 'Uppercase + lowercase + digit + special' },
    { label: 'JWT token expiry',         value: '60 minutes' },
    { label: 'Session timeout',          value: '60 minutes' },
    { label: 'JWT issuer',               value: 'ManuPlan.IAM', mono: true },
    { label: 'JWT audience',             value: 'ManuPlan',     mono: true },
  ];

  // ── Audit & logging (read-only) ───────────────────────────────────────────
  // Storage host intentionally omitted — it's a backend detail that shouldn't be
  // exposed to the admin UI and previously went stale across DB migrations.
  readonly audit: SettingRow[] = [
    { label: 'Audit retention',        value: '90 days' },
    { label: 'Failed login lockout',   value: '5 attempts' },
    { label: 'Audit access',           value: 'Admin · Auditor' },
  ];

  // ── System info (read-only) ───────────────────────────────────────────────
  // Versions come from shared/constants so a single bump propagates everywhere.
  readonly system: SettingRow[] = [
    { label: 'Frontend version', value: APP_VERSION, mono: true },
    { label: 'Angular',          value: ANGULAR_MAJOR, mono: true },
    { label: 'Bootstrap',        value: BOOTSTRAP_MAJOR },
    { label: 'Gateway URL',      value: environment.apiBase, mono: true },
    { label: 'Environment',      value: environment.production ? 'Production' : 'Development' },
  ];

  // ── Actions ───────────────────────────────────────────────────────────────

  // Persist preference and toggle the CSS class on <body> immediately
  toggleCompact(): void {
    const next = !this.compactLayout();
    this.compactLayout.set(next);
    localStorage.setItem('manuplan.compact', String(next));
    document.body.classList.toggle('compact', next);
    this.toast.info(`Layout: ${next ? 'compact' : 'comfortable'}`);
  }

  // Wipes all local storage/session data then signs the user out
  async clearCache(): Promise<void> {
  const ok = await this.confirm.ask({
    title:        'Clear local cache?',
    message:      'This removes stored token, theme, and preferences. You will be signed out.',
    danger:       true,
    confirmLabel: 'Clear cache',
  });
  if (!ok) return;

  localStorage.clear();
  sessionStorage.clear();
  this.toast.success('Cache cleared. Signing out…');
  // Brief delay so the toast is visible before navigation
  setTimeout(() => this.auth.logout(), 800);
}

async signOutEverywhere(): Promise<void> {
  const ok = await this.confirm.ask({
    title:        'Sign out?',
    message:      'End your session on this device.',
    confirmLabel: 'Sign out',
    danger:       true,
  });
  if (!ok) return;
  this.auth.logout();
}
}
