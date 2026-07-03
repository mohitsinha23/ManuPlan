import { Component, signal, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule }   from '@angular/forms';
import { RouterLink }    from '@angular/router';
import { HttpClient }    from '@angular/common/http';
import {
  TablerIconComponent,
  IconMail, IconArrowLeft, IconCheck, IconArrowRight,
  IconLock, IconShieldLock,
} from '@tabler/icons-angular';
import { environment } from '../../../../environments/environment';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector:    'app-forgot-password',
  standalone:  true,
  imports:     [FormsModule, RouterLink, TablerIconComponent, TranslocoModule],
  templateUrl: './forgot-password.html',
  styleUrl:    './forgot-password.scss',
})
export class ForgotPassword {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly http       = inject(HttpClient);   // direct HTTP for the reset endpoint
  private readonly destroyRef = inject(DestroyRef);   // used to cancel subscriptions on destroy

  private readonly api = `${environment.api.iam}/auth`;  // IAM service base URL

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    mail:   IconMail,
    back:   IconArrowLeft,
    check:  IconCheck,
    arrow:  IconArrowRight,
    lock:   IconLock,
    shield: IconShieldLock,
  };

  // ── State ─────────────────────────────────────────────────────────────────
  readonly email     = signal('');
  readonly isLoading = signal(false);
  readonly errorMsg  = signal('');
  // True after a successful (or silently-swallowed 404) response
  readonly sent      = signal(false);

  // ── Submit ────────────────────────────────────────────────────────────────
  submit(): void {
    const em = this.email().trim();
    if (!em) { this.errorMsg.set('Please enter your email address.'); return; }
    if (!em.includes('@')) { this.errorMsg.set('Please enter a valid email address.'); return; }

    this.isLoading.set(true);
    this.errorMsg.set('');

    this.http.post(`${this.api}/forgot-password`, { email: em }).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isLoading.set(false);
        this.sent.set(true);
      },
      error: (err) => {
        // Always show success on 404 to prevent email enumeration attacks
        if (err.status === 404) {
          this.isLoading.set(false);
          this.sent.set(true);
          return;
        }
        this.errorMsg.set(err?.error?.message ?? 'Something went wrong. Please try again.'); // fallback if null
        this.isLoading.set(false);
      },
    });
  }
}
