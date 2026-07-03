import { Injectable, signal, computed, inject, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { NotificationRow } from './notification.model';

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
  private readonly http = inject(HttpClient); // provides HTTP methods for API calls
  private readonly api  = environment.api.notifications; // base URL for notification endpoints
  private readonly notify = environment.Notification;; // config block: URLs, intervals, status strings

  // ── State signals ─────────────────────────────────────────────────
  readonly notifications = signal<NotificationRow[]>([]); // full list shown in the panel
  readonly unreadCount   = signal(0);                     // badge number in the navbar
  readonly isOpen        = signal(false);                 // whether the notification panel is visible

  // Derived signal — true whenever there is at least one unread notification
  readonly hasUnread = computed(() => this.unreadCount() > 0);

  private pollInterval: ReturnType<typeof setInterval> | null = null; // handle for clearing the timer

  // ── Polling ───────────────────────────────────────────────────────

  // Fetches the unread count immediately, then repeats on the configured interval
  startPolling(): void {
    this.fetchUnreadCount();
    this.pollInterval = setInterval(() => this.fetchUnreadCount(), this.notify.setTime);
  }

  // Clears the interval; safe to call even if polling was never started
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

  // Sets the panel open and eagerly loads the full notification list
  openNotifications(): void {
    this.isOpen.set(true);
    this.fetchAll();
  }

  closeNotifications(): void {
    this.isOpen.set(false);
  }

  toggleNotifications(): void {
    if (this.isOpen()) {
      this.closeNotifications();
    } else {
      this.openNotifications();
    }
  }

  // ── Read actions ──────────────────────────────────────────────────

  // Optimistically updates the local signal before the server confirms, keeping the UI responsive
  markRead(id: string): void {
    this.http.patch(`${this.api}/${id}${this.notify.readurl}`, {}).subscribe({
      next: () => {
        this.notifications.update(list =>
          list.map(n => n.notificationID === id
            ? { ...n, isRead: true, status: this.notify.read, readAt: new Date().toISOString() }
            : n
          )
        );
        this.unreadCount.update(c => Math.max(0, c - 1)); // never go below 0
      },
    });
  }

  markAllRead(): void {
    this.http.patch(`${this.api}${this.notify.readall}`, {}).subscribe({
      next: () => {
        // Spread each item to a new object so Angular detects the signal change
        this.notifications.update(list =>
          list.map(n => ({ ...n, isRead: true, status: this.notify.read, readAt: new Date().toISOString() }))
        );
        this.unreadCount.set(0);
      },
    });
  }

  // ── Private fetchers ──────────────────────────────────────────────

  // Called on the polling interval — only fetches the count, not the full list
  private fetchUnreadCount(): void {
    this.http.get<any>(`${this.api}${this.notify.unread}`).subscribe({
      next: res => this.unreadCount.set(res?.data?.count ?? 0), // fallback if null
    });
  }

  private fetchAll(): void {
    this.http.get<any>(`${this.api}${this.notify.my}`).subscribe({
      next: res => this.notifications.set(res?.data ?? []), // fallback if null
    });
  }
}
