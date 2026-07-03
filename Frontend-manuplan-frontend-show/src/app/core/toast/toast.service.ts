import { Injectable, signal } from '@angular/core';

// ── Toast Types ───────────────────────────────────────────────────
export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface Toast {
  id:       number;
  type:     ToastType;
  message:  string;
  duration: number;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1; // auto-incrementing ID ensures each toast is uniquely dismissible

  // Reactive list of active toasts; the container component reads this signal directly
  readonly toasts = signal<Toast[]>([]);

  // Adds a toast and schedules auto-dismiss; pass duration=0 to keep it until manually closed
  show(message: string, type: ToastType = 'info', duration = 4000): void {
    const id = this.nextId++;
    this.toasts.update(list => [...list, { id, type, message, duration }]); // append without mutating
    if (duration > 0) {
      setTimeout(() => this.dismiss(id), duration); // schedule removal after duration ms
    }
  }

  // Convenience wrappers — error stays 1 second longer to give the user time to read it
  success(msg: string, duration = 4000) { this.show(msg, 'success', duration); }
  error  (msg: string, duration = 5000) { this.show(msg, 'error',   duration); }
  warning(msg: string, duration = 4500) { this.show(msg, 'warning', duration); }
  info   (msg: string, duration = 4000) { this.show(msg, 'info',    duration); }

  // Removes a single toast by its ID
  dismiss(id: number): void {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }

  // Clears all active toasts at once (e.g. on navigation)
  clear(): void {
    this.toasts.set([]);
  }
}
