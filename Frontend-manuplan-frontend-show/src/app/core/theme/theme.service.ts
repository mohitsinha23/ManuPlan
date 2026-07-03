import { Injectable, signal, effect } from '@angular/core';
import { environment } from '../../../environments/environment';

// ── Types ────────────────────────────────────────────────────
export type ThemeMode = typeof environment.themes.dark | typeof environment.themes.light; // 'dark' | 'light'

const STORAGE_KEY = environment.themes.key; // localStorage key used to persist the chosen theme

// ── Service ──────────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly constants = environment.themes;

  // Reads the saved theme on startup; defaults to dark if nothing is stored
  readonly mode = signal<ThemeMode>(
    (localStorage.getItem(STORAGE_KEY) as ThemeMode) ?? this.constants.dark // fallback if null
  );

  constructor() {
    // effect() runs whenever mode() changes — keeps the DOM class and localStorage in sync
    effect(() => {
      const m = this.mode();
      // toggles the 'light' class on <body>; absence of the class means dark theme
      document.body.classList.toggle(this.constants.light, m === this.constants.light);
      localStorage.setItem(STORAGE_KEY, m); // persist the chosen theme across refreshes
    });
  }

  // ── Public API ───────────────────────────────────────────────
  // Flips between dark and light; the effect above handles the DOM update
  toggle(): void {
    this.mode.set(this.mode() === this.constants.dark ? this.constants.light : this.constants.dark);
  }

  // Directly sets a specific theme mode
  set(mode: ThemeMode): void {
    this.mode.set(mode);
  }
}
