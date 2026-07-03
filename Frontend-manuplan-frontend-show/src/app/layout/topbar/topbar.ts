import { Component, inject, signal, computed, ElementRef, HostListener } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ThemeService } from '../../core/theme/theme.service';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/notifications/notification.service';
import { TaskService } from '../../core/tasks/task.service';
import {
  TablerIconComponent,
  IconMoon, IconSun, IconSearch, IconBell,
  IconMessage, IconHelp, IconLogout,
  IconLanguage, IconChevronDown, IconClipboardList, IconMenu2,
} from '@tabler/icons-angular';
import { Router } from '@angular/router';
import { LanguageService, LANGUAGES } from '../../core/language/language.service';
import { TranslocoModule } from '@jsverse/transloco';

@Component({
  selector: 'app-topbar',
  standalone: true,
  templateUrl: './topbar.html',
  styleUrl: './topbar.scss',
  imports: [TablerIconComponent, TranslocoModule, CommonModule, DatePipe],
})
export class Topbar {
  // ── Dependencies ─────────────────────────────────────────
  readonly themes   = inject(ThemeService);        // manages light/dark theme toggle
  readonly auth     = inject(AuthService);          // current user info and logout
  readonly notifSvc = inject(NotificationService);  // notification panel open/close state
  readonly taskSvc  = inject(TaskService);          // task panel open/close state
  private readonly router = inject(Router);         // navigation to profile page
  readonly lang   = inject(LanguageService);        // active locale and language switching
  // Used by onDocumentClick to detect clicks outside this component.
  private readonly el = inject(ElementRef); // reference to this component's root DOM node

  // ── Icon references ───────────────────────────────────────
  // Grouped icon references so the template doesn't import icons directly.
  readonly icons = {
    moon:          IconMoon,
    sun:           IconSun,
    search:        IconSearch,
    bell:          IconBell,
    message:       IconMessage,
    help:          IconHelp,
    logout:        IconLogout,
    language:      IconLanguage,
    chevronDown:   IconChevronDown,
    clipboardList: IconClipboardList,
    menu:          IconMenu2,
  };

  // ── Mobile nav ────────────────────────────────────────────
  // Toggles the mobile sidebar drawer via a CSS class on <body>.
  toggleMobileNav(): void {
    document.body.classList.toggle('mobile-nav-open');
  }

  // ── Language dropdown ──────────────────────────────────────
  readonly languages     = LANGUAGES;          // full list of supported locales
  readonly langOpen      = signal(false);      // whether the dropdown is visible
  readonly langSearch    = signal('');         // live search query typed by the user

  // Derives the full language object for the currently active locale code.
  readonly currentLang = computed(() =>
    LANGUAGES.find(l => l.code === this.lang.activeLang()) // safe navigation if null
  );

  // Filters the language list in real-time as the user types in the search box.
  readonly filteredLangs = computed(() => {
    const q = this.langSearch().toLowerCase();
    if (!q) return [...LANGUAGES]; // spread to avoid mutating the original array
    return [...LANGUAGES].filter(l =>
      l.name.toLowerCase().includes(q) ||
      l.native.toLowerCase().includes(q) ||
      l.code.toLowerCase().includes(q)
    );
  });

  // ── Outside-click handler ─────────────────────────────────
  // Close all dropdowns when the user clicks anywhere outside this component.
  @HostListener('document:click', ['$event.target'])
  onDocumentClick(target: EventTarget | null): void {
    if (!this.el.nativeElement.contains(target)) { // safe navigation if null
      this.langOpen.set(false);
      this.langSearch.set('');
      this.notifSvc.closeNotifications();
      this.taskSvc.closeTasks();
    }
  }

  toggleLangDropdown(e: Event): void {
    // stopPropagation prevents onDocumentClick from immediately closing what we just opened.
    e.stopPropagation();
    this.langOpen.update(v => !v);
    if (!this.langOpen()) this.langSearch.set(''); // clear search when closing
  }

  selectLang(code: string, e: Event): void {
    e.stopPropagation(); // prevent the document click handler from closing first
    this.lang.setLang(code as ReturnType<typeof this.lang.activeLang>);
    this.langOpen.set(false);
    this.langSearch.set('');
  }

  // ── Theme / auth shortcuts ────────────────────────────────
  setLight() { if (this.themes.mode() === 'dark')  this.themes.toggle(); } // only toggle if currently dark
  setDark()  { if (this.themes.mode() === 'light') this.themes.toggle(); } // only toggle if currently light
  logout()   { this.auth.logout(); }
  goToProfile() { this.router.navigate(['/profile']); }
}
