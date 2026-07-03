// ── Notification Model ────────────────────────────────────────────

// Shape of a single notification as returned by the API
export interface NotificationRow {
  notificationID: string;
  entityID:       string;  // ID of the related entity (e.g. work order, inventory item)
  message:        string;
  category:       string;
  severity:       string;
  status:         string;
  createdAt:      string;
  readAt:         string | null; // null if not yet read
  isRead:         boolean;
}

// String-literal unions used for type-safe filtering and display logic
export type NotificationSeverity = 'Info' | 'Warning' | 'Critical';
export type NotificationCategory = 'Planning' | 'Inventory' | 'WorkOrder' | 'Quality' | 'Maintenance' | 'System';
