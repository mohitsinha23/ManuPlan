import { Component, signal, computed, inject, ElementRef, HostListener, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule }  from '@angular/forms';
import { RouterLink }   from '@angular/router';
import {
  TablerIconComponent,
  IconMail, IconLock, IconEye, IconEyeOff, IconArrowRight,
  IconKey, IconSparkles,
  IconSun, IconMoon, IconLanguage, IconChevronDown,
} from '@tabler/icons-angular';
import { AuthService, LoginResult } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { ToastContainer } from '../../../core/toast/toast-container';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
import { ThemeService } from '../../../core/theme/theme.service';
import { LanguageService, LANGUAGES } from '../../../core/language/language.service';

@Component({
  selector: 'app-login',
  standalone: true,
  templateUrl: './login.html',
  styleUrl: './login.scss',
  imports: [FormsModule, RouterLink, TablerIconComponent, ToastContainer, TranslocoModule],
})
export class Login {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly auth       = inject(AuthService);       // handles login / OTP verify / session
  private readonly destroyRef = inject(DestroyRef);        // used to cancel subscriptions on destroy
  private readonly toast      = inject(ToastService);      // in-app notification toasts
  private readonly transloco  = inject(TranslocoService);  // i18n string translator
  readonly themes             = inject(ThemeService);      // light/dark theme toggle
  readonly lang               = inject(LanguageService);   // active UI language
  // Used to detect outside clicks and close the language dropdown
  private readonly el         = inject(ElementRef);        // reference to this component's DOM root

  // ── Form state signals ────────────────────────────────────────────────────
  readonly email        = signal('');
  readonly password     = signal('');
  readonly rememberMe   = signal(true);
  readonly showPassword = signal(false);
  readonly isLoading    = signal(false);
  readonly errorMsg     = signal('');
  // Two-step login: 'login' collects credentials, 'otp' collects the one-time code
  readonly step = signal<'login' | 'otp'>('login');
  readonly otpCode = signal('');

  // ── Language dropdown ─────────────────────────────────────────────────────
  readonly languages    = LANGUAGES;
  readonly langOpen     = signal(false);
  readonly langSearch   = signal('');

  // Finds the full language object matching the currently active language code
  readonly currentLang = computed(() =>
    LANGUAGES.find(l => l.code === this.lang.activeLang())
  );

  // Filters language list in real time as the user types in the search box
  readonly filteredLangs = computed(() => {
    const q = this.langSearch().toLowerCase();
    if (!q) return [...LANGUAGES];
    return [...LANGUAGES].filter(l =>
      l.name.toLowerCase().includes(q) ||
      l.native.toLowerCase().includes(q) ||
      l.code.toLowerCase().includes(q)
    );
  });

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    mail: IconMail, lock: IconLock, eye: IconEye, eyeOff: IconEyeOff,
    arrow: IconArrowRight, key: IconKey, sparkles: IconSparkles,
    sun: IconSun, moon: IconMoon, language: IconLanguage, chevronDown: IconChevronDown,
  };

  // ── Dropdown helpers ──────────────────────────────────────────────────────

  // Close language dropdown when clicking outside the component
  @HostListener('document:click', ['$event.target'])
  onDocumentClick(target: EventTarget | null): void {
    if (!this.el.nativeElement.contains(target)) {
      this.langOpen.set(false);
      this.langSearch.set('');
    }
  }

  toggleLangDropdown(e: Event): void {
    e.stopPropagation();
    this.langOpen.update(v => !v);
    if (!this.langOpen()) this.langSearch.set('');
  }

  selectLang(code: string, e: Event): void {
    e.stopPropagation();
    this.lang.setLang(code as ReturnType<typeof this.lang.activeLang>);
    this.langOpen.set(false);
    this.langSearch.set('');
  }

  // ── Theme helpers ─────────────────────────────────────────────────────────
  setLight() { if (this.themes.mode() === 'dark')  this.themes.toggle(); }
  setDark()  { if (this.themes.mode() === 'light') this.themes.toggle(); }

  togglePassword(): void {
    this.showPassword.set(!this.showPassword());
  }
  onSubmit(): void 
  {
    if (!this.email() || !this.password()) {
      this.toast.error(this.transloco.translate('auth.login.errorRequired'));
      return;
    }
    this.isLoading.set(true);

    this.auth.login(this.email(), this.password()).pipe(
      takeUntilDestroyed(this.destroyRef))
      .subscribe
      (
          {
          next: (result: LoginResult) => 
          {
            this.isLoading.set(false);
            if (result.step === 'otp_required') {
              this.step.set('otp');
            } 
            else 
            {
              this.toast.success(this.transloco.translate('auth.login.welcomeBack'));
            }
          },
          error: () => {
          this.isLoading.set(false);
          this.toast.error(this.transloco.translate('auth.login.errorInvalid'));
          },
      }
    );
  }

  onVerifyOtp(): void {
  if (!this.otpCode()) return;
  this.isLoading.set(true);

  this.auth.verifyOtp(this.email(), this.otpCode()).pipe(
    takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
  ).subscribe({
    next: () => {
      this.isLoading.set(false);
      this.toast.success(this.transloco.translate('auth.login.welcomeBack'));
    },
    error: () => {
      this.isLoading.set(false);
      this.toast.error('Invalid or expired OTP');
    },
  });
}
}
