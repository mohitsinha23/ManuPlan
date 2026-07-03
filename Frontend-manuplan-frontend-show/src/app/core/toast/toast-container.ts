import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  TablerIconComponent,
  IconCheck, IconAlertCircle, IconAlertTriangle, IconInfoCircle, IconX,
} from '@tabler/icons-angular';
import { ToastService, ToastType } from './toast.service';

// Fixed-position overlay that renders all active toasts from ToastService
@Component({
  selector: 'app-toast-container',
  standalone: true,
  imports: [CommonModule, TablerIconComponent],
  template: `
    <div class="toast-stack">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast t-{{ t.type }}">
          <div class="toast-rail"></div>
          <div class="toast-icon d-flex align-items-center justify-content-center">
            <tabler-icon [icon]="iconFor(t.type)" [size]="15" />
          </div>
          <div class="toast-msg">{{ t.message }}</div>
          <button class="toast-close" (click)="toast.dismiss(t.id)" aria-label="Close">
            <tabler-icon [icon]="icons.x" [size]="13" />
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    :host { display: contents; }

    .toast-stack {
      position: fixed;
      top: 80px; right: 22px;
      display: flex;
      flex-direction: column;
      gap: 10px;
      z-index: 9999;
      pointer-events: none;
    }

    .toast {
      display: grid;
      grid-template-columns: 4px 32px 1fr 28px;
      align-items: center;
      gap: 10px;
      min-width: 280px;
      max-width: 380px;
      padding: 10px 12px;
      background: var(--bg-card);
      border: 1px solid var(--border);
      border-radius: 10px;
      backdrop-filter: blur(20px);
      -webkit-backdrop-filter: blur(20px);
      box-shadow: 0 10px 32px -8px rgba(0,0,0,.45);
      pointer-events: auto;
      animation: toast-slide-in .35s cubic-bezier(.34,1.56,.64,1) both;
    }

    .toast-rail {
      align-self: stretch;
      border-radius: 99px;
    }

    .toast-icon {
      width: 28px; height: 28px;
      border-radius: 7px;
    }

    .toast-msg {
      font-size: 12.5px;
      color: var(--text-primary);
      font-weight: 500;
      line-height: 1.4;
      word-break: break-word;
    }

    .toast-close {
      width: 24px; height: 24px;
      border-radius: 6px;
      background: transparent;
      border: 1px solid transparent;
      color: var(--text-muted);
      cursor: pointer;
      display: flex; align-items: center; justify-content: center;
      transition: all .2s;

      &:hover {
        background: rgba(255,255,255,.08);
        color: var(--text-primary);
      }
    }

    /* ── Variants ── */
    .t-success {
      .toast-rail { background: linear-gradient(180deg, #10B981, #00FFAA); box-shadow: 0 0 10px rgba(16,185,129,.5); }
      .toast-icon { background: rgba(16,185,129,.18);  color: #6EE7B7; }
    }
    .t-error {
      .toast-rail { background: linear-gradient(180deg, #EF4444, #DC2626); box-shadow: 0 0 10px rgba(239,68,68,.5); }
      .toast-icon { background: rgba(239,68,68,.18);   color: #FCA5A5; }
    }
    .t-warning {
      .toast-rail { background: linear-gradient(180deg, #FBBF24, #F59E0B); box-shadow: 0 0 10px rgba(251,191,36,.5); }
      .toast-icon { background: rgba(251,191,36,.18);  color: #FCD34D; }
    }
    .t-info {
      .toast-rail { background: linear-gradient(180deg, #635BFF, #00D4FF); box-shadow: 0 0 10px rgba(99,91,255,.5); }
      .toast-icon { background: rgba(99,91,255,.18);   color: #A5B4FC; }
    }

    @keyframes toast-slide-in {
      from { opacity: 0; transform: translateX(40px) scale(.96); }
      to   { opacity: 1; transform: translateX(0)    scale(1); }
    }
  `],
})
export class ToastContainer {
  readonly toast = inject(ToastService); // provides the reactive toasts signal and dismiss()

  // Pre-loaded icon references — avoids a switch/map in the template
  readonly icons = {
    success: IconCheck,
    error:   IconAlertCircle,
    warning: IconAlertTriangle,
    info:    IconInfoCircle,
    x:       IconX,
  };

  // Resolves a ToastType string to its corresponding Tabler icon component
  iconFor(type: ToastType): any {
    return this.icons[type];
  }
}
