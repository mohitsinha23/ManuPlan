
// ── Sentinel values ───────────────────────────────────────────────────────────
// Used as a placeholder ID when no real entity has been selected or created yet.
export const DEFAULT_GUID = '00000000-0000-0000-0000-000000000000';

// ── Quality thresholds ────────────────────────────────────────────────────────
// Minimum quality pass rate (50%) — results below this threshold are flagged as failures.
export const QUALITY_PASS_THRESHOLD = 0.5; // expressed as a decimal fraction (0.5 = 50%)

// ── Formatting defaults ───────────────────────────────────────────────────────
/** Display currency + locale used for money formatting. */
export const DEFAULT_CURRENCY = 'USD';
export const DEFAULT_LOCALE   = 'en-US'; // controls number/date formatting via Intl API

/** Default page size for paginated tables. */
export const DEFAULT_PAGE_SIZE = 25;

/**
 * Canonical inventory location names.
 * IMPORTANT: backend matches these by "contains" (e.g. name contains "Raw Material"),
 * so the exact strings must not change.
 */
export const LOCATION_NAMES = {
  RAW_MATERIAL: 'Raw Material Store',
  COMPONENT:    'Component Store',
  FG_WAREHOUSE: 'FG Warehouse',
  SCRAP:        'Scrap Zone',
  QA_HOLD:      'QA Hold',
} as const;

/** Product types (order matters — used for numeric enum indexing). */
export const PRODUCT_TYPES = ['Finished', 'Component', 'Raw'] as const; // as const = read-only tuple, no mutation

// ────────────────────────────────────────────────────────────────────
// Display thresholds
// ────────────────────────────────────────────────────────────────────

/** Below this absolute variance, a cycle-count row is "low" (yellow);
 *  at or above, it is "high" (red). */
export const VARIANCE_LOW_THRESHOLD = 5;

// ────────────────────────────────────────────────────────────────────
// Short-ID prefixes — used for human-readable identifiers like CC-3,
// PRD-ABC123, etc. Centralized so renaming a prefix is one change.
// ────────────────────────────────────────────────────────────────────
export const SHORT_ID_PREFIX = {
  PRODUCT:        'PRD',
  WORK_ORDER:     'WO',
  CYCLE_COUNT:    'CC',
  MOVEMENT:       'MV',
  USER:           'USR',
  ALERT:          'AL',
  MAINTENANCE_WO: 'MWO',
} as const;

// ────────────────────────────────────────────────────────────────────
// Canonical role names — must match IAMDB.Users.Role values exactly
// (the backend role check is case-sensitive).
// ────────────────────────────────────────────────────────────────────
export const ROLES = {
  ADMIN:       'Admin',
  PLANNER:     'Planner',
  SUPERVISOR:  'Supervisor',
  OPERATOR:    'Operator',
  QUALITY:     'Quality',
  MATERIAL:    'Material',
  MAINTENANCE: 'Maintenance',
  FINANCE:     'Finance',
  AUDITOR:     'Auditor',
} as const;
// Derive a union type from the ROLES values — use this as a type instead of plain string.
// e.g. RoleName = 'Admin' | 'Planner' | 'Supervisor' | ...
export type RoleName = typeof ROLES[keyof typeof ROLES];

// ────────────────────────────────────────────────────────────────────
// App metadata (displayed in Settings page)
// ────────────────────────────────────────────────────────────────────
export const APP_VERSION    = '0.1.0'; // shown in the Settings page footer
export const ANGULAR_MAJOR  = '20';
export const BOOTSTRAP_MAJOR = '5.3';
