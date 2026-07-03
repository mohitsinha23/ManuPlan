import { Injectable, inject } from '@angular/core';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { ConfirmDialog } from './confirm-dialog';

// ── Options ───────────────────────────────────────────────────────
export interface ConfirmOptions {
  title?:        string;
  message:       string;
  confirmLabel?: string;
  cancelLabel?:  string;
  danger?:       boolean; // when true switches icon and button to red destructive style
}

@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly modal = inject(NgbModal); // provides modal open/close API from ng-bootstrap

  // Opens the confirm dialog and returns a Promise<boolean> — true if confirmed, false if dismissed
  ask(options: ConfirmOptions): Promise<boolean> {
    const ref = this.modal.open(ConfirmDialog, {
      centered:  true,
      size:      'sm',
      backdrop:  'static',   // prevents accidental close by clicking outside
      windowClass: 'manuplan-modal',
    });
    // Copies all option properties onto the component instance as @Input values
    Object.assign(ref.componentInstance, options);
    return ref.result.then(
      v => v === true,  // resolve branch: user clicked Confirm
      () => false,      // reject branch: user clicked Cancel or dismissed
    );
  }
}
