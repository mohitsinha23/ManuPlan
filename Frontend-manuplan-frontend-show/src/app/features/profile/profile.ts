import { Component, inject, signal, computed, effect } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
import { HttpClient } from '@angular/common/http';
import {
  TablerIconComponent,
  IconUser, IconMail, IconShieldLock, IconKey, IconLogout,
  IconCheck, IconCalendar, IconId,
} from '@tabler/icons-angular';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/toast/toast.service';
import { Card } from '../../shared/components/card/card';
import { Pill } from '../../shared/components/pill/pill';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-profile',
  standalone: true,
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
  imports: [CommonModule, DatePipe, FormsModule, TablerIconComponent, Card, Pill, TranslocoModule],
})
export class Profile {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly http      = inject(HttpClient);            // direct HTTP for password PATCH
  readonly auth              = inject(AuthService);           // current user session and info
  readonly toast             = inject(ToastService);          // in-app notification toasts
  private readonly transloco = inject(TranslocoService);      // i18n string translator

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    user: IconUser, mail: IconMail, shield: IconShieldLock,
    key: IconKey, logout: IconLogout, check: IconCheck,
    calendar: IconCalendar, id: IconId,
  };

  // ── Password change state signals ─────────────────────────────────────────
  readonly newPassword     = signal('');
  readonly confirmPassword = signal('');
  readonly savingPassword  = signal(false);

  readonly avatarUrl = signal<string>('');
  readonly initials  = computed(() => this.auth.user()?.initials ?? '??'); // safe navigation if null
  readonly isAdmin   = computed(() => this.auth.user()?.role === 'Admin'); // safe navigation if null

  constructor() {
    // Re-compute avatar whenever the logged-in user changes (e.g. after profile update)
    effect(async () => {
      const email = this.auth.user()?.email;  // safe navigation if null
      if (!email) { this.avatarUrl.set(''); return; }
      // Hash email via SHA-256 to fetch the Gravatar avatar
      const hash = await this.sha256(email.toLowerCase().trim());
      // d=identicon → unique geometric fallback per email if no real Gravatar exists
      this.avatarUrl.set(`https://www.gravatar.com/avatar/${hash}?d=identicon&s=160`);
    });
  }

  // Uses the Web Crypto API (built into modern browsers) — no external library needed
  private async sha256(text: string): Promise<string> {
    const buf = new TextEncoder().encode(text);
    const hashBuf = await crypto.subtle.digest('SHA-256', buf);
    return Array.from(new Uint8Array(hashBuf))
      .map(b => b.toString(16).padStart(2, '0'))
      .join('');
  }

  // ── Password change ───────────────────────────────────────────────────────
  changePassword(): void {
    const u = this.auth.user();
    if (!u) return;

    if (this.newPassword().length < 8) {
      this.toast.error(this.transloco.translate('profile.password.errorWeak'));
      return;
    }
    // Must contain uppercase, lowercase, digit, and special character
    const pwdRegex = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$/;
    if (!pwdRegex.test(this.newPassword())) {
      this.toast.error(this.transloco.translate('profile.password.errorWeak'));
      return;
    }
    if (this.newPassword() !== this.confirmPassword()) {
      this.toast.error(this.transloco.translate('profile.password.errorMismatch'));
      return;
    }

    this.savingPassword.set(true);
    // Self-service endpoint: works for ANY role on their own userId.
    // Backend validates the JWT subject matches the path id → no impersonation.
    this.http.patch(
      `${environment.api.iam}/users/password/${u.userId}`,
      { newPassword: this.newPassword() }
    ).subscribe({
      next: () => {
        this.savingPassword.set(false);
        this.newPassword.set('');
        this.confirmPassword.set('');
        this.toast.success(this.transloco.translate('profile.password.toastSuccess'));
      },
      error: (err) => {
        this.savingPassword.set(false);
        this.toast.error(err?.error?.message ?? this.transloco.translate('profile.password.toastError')); // fallback if null
      },
    });
  }

  logout(): void {
    this.auth.logout();
  }
}
