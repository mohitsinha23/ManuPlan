import { Component, Input } from '@angular/core';
import { NgTemplateOutlet }  from '@angular/common';

// Column definition — passed in by parent dashboard
export interface TableColumn {
  key   : string;   // matches key in row object
  label : string;   // header text — rendered UPPERCASE automatically
  mono? : boolean;  // true → JetBrains Mono, accent color (IDs, timestamps)
  align?: 'left' | 'center' | 'right'; // default: left
}

// Reusable table that renders any array of objects given a column schema.
// Handles loading skeletons and empty-state messages without extra code in parents.
@Component({
  selector:    'app-data-table',
  standalone:  true,
  imports:     [NgTemplateOutlet],
  templateUrl: './data-table.html',
  styleUrl:    './data-table.scss',
})
export class DataTable {

  // ── Inputs ────────────────────────────────────────────────
  // Column definitions — drives both <th> headers and <td> rendering
  @Input() columns: TableColumn[] = [];

  // Row data — array of objects, keys must match column.key
  @Input() rows: Record<string, unknown>[] = [];

  // Loading state — shows skeleton rows
  @Input() loading: boolean = false;

  // Message shown when rows is empty and not loading
  @Input() emptyMessage: string = 'No data available';

  // ── Helpers ───────────────────────────────────────────────
  // Returns '—' instead of undefined/null so cells never render blank.
  getCellValue(row: Record<string, unknown>, key: string): unknown {
    return row[key] ?? '—'; // fallback if null
  }
}
