import { environment } from "../../../environments/environment";

// ── Task Model ────────────────────────────────────────────────────

// Represents a single task assigned to or by the current user
export interface TaskItem {
  taskID:          string;
  assignedToID:    string;
  assignedByID:    string;
  title:           string;
  description:     string;
  entityID:        string;  // ID of the linked entity (e.g. a work order or maintenance job)
  entityType:      string;
  priority:        string;
  category:        string;
  status:          string;
  dueDate:         string | null;       // null means no deadline set
  completedAt:     string | null;       // null until the task is finished
  completionNote:  string | null;       // optional note added when completing
  createdAt:       string;
  isOverdue:       boolean;             // pre-computed by the server; true if past dueDate and not done
}

// String-literal union types derived from environment constants — ensures only valid values are used
export type TaskStatus   = typeof environment.tasks.pending | typeof environment.tasks.inProgress | typeof environment.tasks.completed | typeof environment.tasks.cancelled;
export type TaskPriority = typeof environment.tasks.low | typeof environment.tasks.medium | typeof environment.tasks.high | typeof environment.tasks.critical;
