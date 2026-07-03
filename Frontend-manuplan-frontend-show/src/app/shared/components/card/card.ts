import { Component, Input } from '@angular/core';

// Card accent — standard or tinted bg variants from demo
export type CardAccent = 'default' | 'purple' | 'amber';

// Generic content container used throughout dashboards.
// Wrap any section with <app-card> to get the consistent glass-card styling.
@Component({
  selector:    'app-card',
  standalone:  true,
  templateUrl: './card.html',
  styleUrl:    './card.scss',
})
export class Card {
  // ── Inputs ────────────────────────────────────────────────
  // Optional title — h3.v4-ct (14px / 600 / --text-primary)
  @Input() title?: string;

  // Optional subtitle — p.v4-cs (11.5px / --text-secondary)
  @Input() subtitle?: string;

  // Accent variant — matches demo cards:
  // 'default' → standard glass card (most cards)
  // 'purple'  → rgba(99,91,255,.18) tint  — Operator WO hero, Audit package (line 951, 1111)
  // 'amber'   → rgba(251,191,36,.15) tint  — Warehouse lot lookup (line 1003)
  @Input() accent: CardAccent = 'default'; // fallback if null
}
