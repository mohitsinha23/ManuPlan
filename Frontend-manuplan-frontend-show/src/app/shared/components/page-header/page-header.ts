import { Component, Input } from '@angular/core';

// Standard page-level header — place at the top of every feature page for consistent titling.
@Component({
  selector:    'app-page-header',
  standalone:  true,
  templateUrl: './page-header.html',
  styleUrl:    './page-header.scss',
})
export class PageHeader {
  // ── Inputs ────────────────────────────────────────────────
  /** Small uppercase eyebrow text above the title (e.g. "PLANNING") */
  @Input() eyebrow?: string; // optional category label rendered in small caps above title

  /** Main page title */
  @Input() title: string = '';

  /** Optional subtitle / description below the title */
  @Input() subtitle?: string;
}
