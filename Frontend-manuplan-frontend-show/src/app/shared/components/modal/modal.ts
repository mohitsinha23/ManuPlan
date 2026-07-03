import { Component, EventEmitter, Input, Output, HostListener } from '@angular/core';
import { IconX, TablerIconComponent } from '@tabler/icons-angular';

export type ModalSize = 'sm' | 'md' | 'lg' | 'xl';

// Generic dialog wrapper — the parent controls visibility via [show] and listens to (closed).
// Actual modal content is projected via ng-content in the template.
@Component({
  selector:    'app-modal',
  standalone:  true,
  imports:     [TablerIconComponent],
  templateUrl: './modal.html',
  styleUrl:    './modal.scss',
})
export class Modal {
  readonly iconX = IconX; // close-button icon reference

  // ── Inputs ────────────────────────────────────────────────
  /** Controls visibility */
  @Input() show: boolean = false;

  /** Modal title shown in header */
  @Input() title: string = '';

  /** Optional subtitle below title */
  @Input() subtitle?: string;

  /** Size variant — controls max-width */
  @Input() size: ModalSize = 'md';

  /** Show close (X) button in header */
  @Input() showClose: boolean = true;

  /** Close when clicking backdrop */
  @Input() closeOnBackdrop: boolean = true;

  // ── Outputs ───────────────────────────────────────────────
  /** Emitted when user requests to close (X, Escape, or backdrop click) */
  @Output() closed = new EventEmitter<void>();

  // ── Close triggers ────────────────────────────────────────
  // Only closes if the click landed on the backdrop itself, not a child element.
  onBackdropClick(event: MouseEvent) {
    if (this.closeOnBackdrop && event.target === event.currentTarget) {
      this.requestClose();
    }
  }

  // Global Escape key handler — only fires when the modal is open.
  @HostListener('document:keydown.escape')
  onEscape() {
    if (this.show) {
      this.requestClose();
    }
  }

  requestClose() {
    this.closed.emit(); // parent listens to (closed) to set show=false
  }
}
