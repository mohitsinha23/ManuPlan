import { Component, Input } from '@angular/core';
import { NgClass }          from '@angular/common';

// Status badge used in tables and cards — maps a semantic variant to its CSS utility class.
export type PillVariant = 'success' | 'danger' | 'warning' | 'info';

@Component({
  selector:    'app-pill',
  standalone:  true,
  imports:     [NgClass],
  templateUrl: './pill.html',
  styleUrl:    './pill.scss',
})
export class Pill {
  // ── Inputs ────────────────────────────────────────────────
  @Input() variant: PillVariant = 'success'; // fallback if null

  // ── CSS helper ────────────────────────────────────────────
  // Translates the semantic variant name to the design-system CSS class (v4-po, v4-pd, etc.).
  get cssClass(): string {
    const map: Record<PillVariant, string> = {
      success: 'v4-po', // green  — "Operational", "Completed"
      danger:  'v4-pd', // red    — "Critical", "Failed"
      warning: 'v4-pw', // amber  — "Pending", "On Hold"
      info:    'v4-pi', // blue   — "In Progress", "Draft"
    };
    return map[this.variant];
  }
}
