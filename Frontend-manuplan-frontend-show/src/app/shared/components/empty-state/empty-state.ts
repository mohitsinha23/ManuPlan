import { Component, Input } from '@angular/core';

export type EmptyStateVariant = 'empty' | 'loading' | 'error';

// Displayed in place of a table or list when there is no data, a load is in progress, or a fetch failed.
@Component({
  selector:    'app-empty-state',
  standalone:  true,
  templateUrl: './empty-state.html',
  styleUrl:    './empty-state.scss',
})
export class EmptyState {
  // ── Inputs ────────────────────────────────────────────────
  /** Display variant: empty (default), loading (spinner), or error */
  @Input() variant: EmptyStateVariant = 'empty'; // controls which template block renders

  /** Main message */
  @Input() message: string = 'No data available';

  /** Optional sub-message / hint */
  @Input() hint?: string;

  /** Optional Tabler icon name (without `ti-` prefix) for empty/error states */
  @Input() icon?: string;
}
