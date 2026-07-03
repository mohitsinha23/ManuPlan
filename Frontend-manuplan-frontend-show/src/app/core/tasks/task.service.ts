import { Injectable, signal, computed, inject, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { TaskItem } from './task.model';

@Injectable({ providedIn: 'root' })
export class TaskService implements OnDestroy {
  private readonly http = inject(HttpClient);          // provides HTTP methods for API calls
  private readonly api  = environment.api.tasks;       // base URL for task endpoints
  // Reuses the same poll interval as notifications for consistency
  private readonly setTime = environment.Notification.setTime;
  private readonly constants = environment.tasks;      // status strings, URL segments

  // ── State signals ─────────────────────────────────────────────────
  readonly tasks        = signal<TaskItem[]>([]);  // full task list loaded when panel opens
  readonly pendingCount = signal(0);               // navbar badge count
  readonly isOpen       = signal(false);           // whether the task panel is visible

  // true whenever pendingCount > 0 — drives the badge indicator in the navbar
  readonly hasPending   = computed(() => this.pendingCount() > 0);

  // Filters to only tasks the user still needs to act on
  readonly activeTasks  = computed(() =>
    this.tasks().filter(t => t.status === this.constants.pending || t.status === this.constants.inProgress)
  );

  private pollInterval: ReturnType<typeof setInterval> | null = null; // handle for clearing the timer

  // ── Polling ───────────────────────────────────────────────────────

  // Fetches the pending count immediately, then polls on the shared notification interval
  startPolling(): void {
    this.fetchPendingCount();
    this.pollInterval = setInterval(() => this.fetchPendingCount(), this.setTime);
  }

  stopPolling(): void {
    if (this.pollInterval !== null) {
      clearInterval(this.pollInterval);
      this.pollInterval = null;
    }
  }

  ngOnDestroy(): void {
    this.stopPolling(); // prevent memory leaks when service is destroyed
  }

  // ── Panel control ─────────────────────────────────────────────────

  // Opens the task panel and loads the full task list for the current user
  openTasks(): void {
    this.isOpen.set(true);
    this.fetchAll();
  }

  closeTasks(): void {
    this.isOpen.set(false);
  }

  toggleTasks(): void {
    if (this.isOpen()) {
      this.closeTasks();
    } else {
      this.openTasks();
    }
  }

  // ── Task actions ──────────────────────────────────────────────────

  // Optimistically flips status to InProgress in the local signal after the PATCH succeeds
  startTask(id: string): void {
    this.http.patch(`${this.api}/${id}${this.constants.start}`, {}).subscribe({
      next: () => {
        this.tasks.update(list =>
          list.map(t => t.taskID === id ? { ...t, status: this.constants.inProgress } : t)
        );
      },
    });
  }

  // Marks complete, records timestamp locally, and decrements the pending badge count
  completeTask(id: string, note?: string): void {
    this.http.patch(`${this.api}/${id}${this.constants.complete}`, { completionNote: note ?? null }).subscribe({ // fallback if null
      next: () => {
        this.tasks.update(list =>
          list.map(t => t.taskID === id
            ? { ...t, status: this.constants.completed, completedAt: new Date().toISOString() }
            : t
          )
        );
        this.pendingCount.update(c => Math.max(0, c - 1)); // never go below 0
      },
    });
  }

  cancelTask(id: string): void {
    this.http.patch(`${this.api}/${id}${this.constants.cancel}`, {}).subscribe({
      next: () => {
        this.tasks.update(list =>
          list.map(t => t.taskID === id ? { ...t, status: this.constants.cancelled } : t)
        );
        this.pendingCount.update(c => Math.max(0, c - 1)); // never go below 0
      },
    });
  }

  // ── Private fetchers ──────────────────────────────────────────────

  // Lightweight poll — only fetches the count to keep the navbar badge current
  private fetchPendingCount(): void {
    this.http.get<any>(`${this.api}${this.constants.pendingCount}`).subscribe({
      next: res => this.pendingCount.set(res?.data?.count ?? 0), // fallback if null
    });
  }

  private fetchAll(): void {
    this.http.get<any>(`${this.api}/my`).subscribe({
      next: res => this.tasks.set(res?.data ?? []), // fallback if null
    });
  }
}
