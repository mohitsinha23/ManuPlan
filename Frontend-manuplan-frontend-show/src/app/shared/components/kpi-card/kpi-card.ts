import { Component, Input }  from '@angular/core';
import { NgClass, NgIf }     from '@angular/common';
import { TablerIconComponent } from '@tabler/icons-angular';

// k1–k4 accent variants — exact from demo lines 355-358
export type KpiAccent   = 'k1' | 'k2' | 'k3' | 'k4';

// Delta direction — v4-up / v4-dn / v4-nu — demo lines 368-370
export type KpiDeltaDir = 'up' | 'down' | 'neutral';

// Summary metric tile used at the top of every dashboard — shows a label, big value, icon, and trend delta.
@Component({
  selector:    'app-kpi-card',
  standalone:  true,
  imports:     [NgClass, NgIf, TablerIconComponent],
  templateUrl: './kpi-card.html',
  styleUrl:    './kpi-card.scss',
})
export class KpiCard {

  // ── Required inputs ───────────────────────────────────────
  // Label — 11px / 500 / --text-secondary  (e.g. "Active MPS lines")
  @Input({ required: true }) label!: string;

  // Big value — 26px / 600              (e.g. "42", "$1.84M", "94%")
  @Input({ required: true }) value!: string | number;

  // Accent — drives top strip gradient + icon box tint
  @Input({ required: true }) accent!: KpiAccent;

  // ── Optional inputs ───────────────────────────────────────
  // Tabler icon object — imported and passed in by parent
  // e.g. import { IconCalendarTime } from '@tabler/icons-angular'
  @Input() icon?: any;

  // Optional delta text  (e.g. "+3 this week", "2 critical")
  @Input() delta?: string;

  // Delta direction — controls v4-up / v4-dn / v4-nu class
  @Input() deltaDir: KpiDeltaDir = 'neutral'; // fallback if null

  // ── Computed CSS helpers ──────────────────────────────────
  // Builds the CSS class map for the host element — always includes the accent modifier.
  get rootClasses(): Record<string, boolean> {
    return {
      'v4-kpi'       : true,
      ['v4-kpi--' + this.accent]: true,   // k1 / k2 / k3 / k4
    };
  }

  // Maps deltaDir to its corresponding CSS utility class.
  get deltaClass(): string {
    const map: Record<KpiDeltaDir, string> = {
      up     : 'v4-up',  // green upward arrow
      down   : 'v4-dn',  // red downward arrow
      neutral: 'v4-nu',  // grey neutral indicator
    };
    return map[this.deltaDir];
  }
}
