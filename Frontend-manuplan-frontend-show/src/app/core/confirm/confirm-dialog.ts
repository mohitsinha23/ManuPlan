import { Component, Input, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import {
  TablerIconComponent,
  IconAlertTriangle, IconHelpCircle, IconX,
} from '@tabler/icons-angular';

// Reusable modal that resolves true on confirm and rejects (false) on cancel/dismiss
@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [CommonModule, TablerIconComponent],
  template: `
    <div class="confirm-shell">

      <div class="confirm-head d-flex align-items-start gap-3">
        <div class="head-icon" [class.head-icon--danger]="danger">
          <tabler-icon [icon]="danger ? icons.alert : icons.help" [size]="18" />
        </div>
        <div class="flex-grow-1">
          <h3 class="confirm-title">
            {{ title || (danger ? 'Are you sure?' : 'Confirm') }}
          </h3>
          <p class="confirm-msg">{{ message }}</p>
        </div>
        <button class="close-btn" (click)="active.dismiss()" aria-label="Close">
          <tabler-icon [icon]="icons.x" [size]="14" />
        </button>
      </div>

      <div class="confirm-foot d-flex justify-content-end gap-2">
        <button class="btn btn-ghost" (click)="active.dismiss()">
          {{ cancelLabel || 'Cancel' }}
        </button>
        <button [class]="danger ? 'btn btn-danger' : 'btn btn-primary'"
                (click)="active.close(true)">
          {{ confirmLabel || 'Confirm' }}
        </button>
      </div>

    </div>
  `,
  styles: [`
    :host { display: block; }

    .confirm-shell {
      background: var(--bg-page);
      border: 1px solid var(--border);
      border-radius: 14px;
      overflow: hidden;
    }

    .confirm-head {
      padding: 18px 20px 14px;
    }

    .head-icon {
      width: 40px;
      height: 40px;
      border-radius: 10px;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      background: linear-gradient(135deg, rgba(99,91,255,.2), rgba(124,58,237,.15));
      border: 1px solid rgba(99,91,255,.3);
      color: var(--text-accent);

      &--danger {
        background: linear-gradient(135deg, rgba(239,68,68,.18), rgba(220,38,38,.12));
        border-color: rgba(239,68,68,.4);
        color: #FCA5A5;
      }
    }

    .confirm-title {
      font-size: 15px;
      font-weight: 600;
      color: var(--text-primary);
      margin: 0 0 4px;
      letter-spacing: -0.3px;
    }

    .confirm-msg {
      font-size: 12.5px;
      color: var(--text-secondary);
      margin: 0;
      line-height: 1.5;
    }

    .close-btn {
      width: 28px; height: 28px;
      border-radius: 6px;
      background: transparent;
      border: 1px solid transparent;
      color: var(--text-muted);
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      transition: all .2s;
      flex-shrink: 0;

      &:hover {
        background: rgba(255,255,255,.08);
        color: var(--text-primary);
      }
    }

    .confirm-foot {
      padding: 12px 20px;
      border-top: 1px solid var(--border);
      background: var(--bg-card);
    }
  `],
})
export class ConfirmDialog {
  // ── Inputs (set by ConfirmService via Object.assign) ─────────────
  @Input() title?: string;
  @Input() message = '';
  @Input() confirmLabel?: string;
  @Input() cancelLabel?: string;
  // When true, switches the icon and confirm button to the destructive (red) style
  @Input() danger = false;

  readonly active = inject(NgbActiveModal); // controls this modal instance (close / dismiss)

  // Icon references passed directly to <tabler-icon> — no string lookup needed
  readonly icons = {
    alert: IconAlertTriangle,
    help:  IconHelpCircle,
    x:     IconX,
  };
}
