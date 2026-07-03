import { Component, signal, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  Router, RouterOutlet,
  NavigationStart, NavigationEnd, NavigationCancel, NavigationError,
} from '@angular/router';
import { Topbar }  from '../topbar/topbar';
import { Sidebar } from '../sidebar/sidebar';
import { ToastContainer } from '../../core/toast/toast-container';

// Root layout shell — wraps every authenticated page with sidebar, topbar, and router outlet.
@Component({
  selector: 'app-shell',
  standalone: true,
  templateUrl: './app-shell.html',
  styleUrl: './app-shell.scss',
  imports: [RouterOutlet, Topbar, Sidebar, ToastContainer],
})
export class AppShell {
  // ── Dependencies ─────────────────────────────────────────
  private readonly router = inject(Router); // Angular router — provides navigation events

  // ── Navigation spinner state ──────────────────────────────
  /** True while a route change is in-flight. Used to render the spinner overlay. */
  readonly isNavigating = signal(false); // reactive boolean for the loading spinner

  private navStart = 0; // timestamp (ms) when the last navigation began
  /** Minimum time the spinner stays on-screen, even for instant route resolutions. */
  private readonly MIN_DURATION_MS = 200; // prevents spinner flash on instant navigations

  constructor() {
    // Listen to every router event; takeUntilDestroyed auto-unsubscribes on component teardown.
    this.router.events.pipe(takeUntilDestroyed()).subscribe(event => { // auto-unsubscribe on destroy
      if (event instanceof NavigationStart) {
        this.navStart = performance.now(); // record start time to measure elapsed duration
        this.isNavigating.set(true);
        // Close the mobile drawer on every navigation so it doesn't stay open mid-route.
        document.body.classList.remove('mobile-nav-open');
        return;
      }
      if (
        event instanceof NavigationEnd ||
        event instanceof NavigationCancel ||
        event instanceof NavigationError
      ) {
        // Keep spinner visible for at least MIN_DURATION_MS to avoid flicker on fast navigations.
        const elapsed   = performance.now() - this.navStart;
        const remaining = Math.max(0, this.MIN_DURATION_MS - elapsed); // never negative
        setTimeout(() => this.isNavigating.set(false), remaining);
      }
    });
  }

  // ── Mobile nav ────────────────────────────────────────────
  // Called from the backdrop overlay when the user taps outside the mobile sidebar.
  closeMobileNav(): void {
    document.body.classList.remove('mobile-nav-open');
  }
}
