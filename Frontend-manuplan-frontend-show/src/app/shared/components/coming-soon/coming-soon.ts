import { Component, computed } from '@angular/core';
import { Router } from '@angular/router';
import { inject } from '@angular/core';
import { TablerIconComponent, IconHammer, IconArrowLeft } from '@tabler/icons-angular';

// Placeholder routed to any feature route that hasn't been implemented yet.
// Displays the current URL so developers can confirm the routing is wired correctly.
@Component({
  selector: 'app-coming-soon',
  standalone: true,
  imports: [TablerIconComponent],
  template: `
    <div class="coming-soon-wrap">
      <div class="coming-soon-card">
        <div class="cs-icon-wrap">
          <tabler-icon [icon]="icons.hammer" [size]="36" />
        </div>
        <h2 class="cs-title">Under Construction</h2>
        <p class="cs-sub">
          <strong class="cs-route">{{ currentRoute() }}</strong><br>
          This page is being built. It will be available in a future sprint.
        </p>
        <button class="btn btn-ghost cs-back" (click)="goBack()">
          <tabler-icon [icon]="icons.back" [size]="14" />
          Go back
        </button>
      </div>
    </div>
  `,
  styles: [`
    .coming-soon-wrap {
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 60vh;
      padding: 40px 16px;
    }

    .coming-soon-card {
      text-align: center;
      max-width: 420px;
      width: 100%;
      padding: 40px 32px;
      background: var(--bg-card);
      border: 1px solid var(--border);
      border-radius: 16px;
    }

    .cs-icon-wrap {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 72px;
      height: 72px;
      border-radius: 50%;
      background: rgba(99, 91, 255, .12);
      border: 1px solid rgba(99, 91, 255, .25);
      color: #A5B4FC;
      margin-bottom: 20px;
    }

    .cs-title {
      font-size: 20px;
      font-weight: 700;
      color: var(--text-primary);
      margin: 0 0 10px;
    }

    .cs-sub {
      font-size: 13px;
      color: var(--text-secondary);
      line-height: 1.6;
      margin: 0 0 24px;
    }

    .cs-route {
      font-family: 'JetBrains Mono', monospace;
      font-size: 12px;
      color: var(--text-accent);
      background: var(--bg-card-hover);
      padding: 2px 8px;
      border-radius: 5px;
    }

    .cs-back {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 13px;
    }
  `],
})
export class ComingSoon {
  // ── Dependencies ─────────────────────────────────────────
  private readonly router = inject(Router); // provides current URL for the "under construction" display

  // ── Icon references ───────────────────────────────────────
  readonly icons = { hammer: IconHammer, back: IconArrowLeft }; // passed to <tabler-icon> in template

  // ── State ─────────────────────────────────────────────────
  // Reactively reads the current URL so the card always shows the right route path.
  readonly currentRoute = computed(() => this.router.url); // updates automatically on navigation

  // ── Actions ───────────────────────────────────────────────
  // Uses the browser history API so the back button works without a hardcoded route.
  goBack(): void {
    window.history.back();
  }
}
