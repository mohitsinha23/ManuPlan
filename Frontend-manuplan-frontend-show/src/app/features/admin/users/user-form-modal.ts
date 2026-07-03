import { Component, Input, OnInit, signal, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { forkJoin } from 'rxjs';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import {
  TablerIconComponent,
  IconX, IconUserPlus, IconUserCheck,
} from '@tabler/icons-angular';
import { IamService, UserRow } from '../../../core/services/iam.service';
import { ToastService } from '../../../core/toast/toast.service';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';

export type UserFormMode = 'create' | 'edit';

@Component({
  selector: 'app-user-form-modal',
  standalone: true,
  imports: [CommonModule, FormsModule, TablerIconComponent, TranslocoModule],
  template: `
    <div class="modal-shell">

      <!-- Header -->
      <div class="modal-head d-flex justify-content-between align-items-center">
        <div class="d-flex align-items-center gap-2">
          <div class="head-icon d-flex align-items-center justify-content-center">
            <tabler-icon [icon]="mode === 'create' ? icons.plus : icons.check" [size]="16" />
          </div>
          <div>
            <h3 class="modal-title">
              {{ mode === 'create' ? ('userForm.createTitle' | transloco) : ('userForm.editTitle' | transloco) }}
            </h3>
            <p class="modal-sub">
              {{ mode === 'create' ? ('userForm.createSubtitle' | transloco) : user?.email }}
            </p>
          </div>
        </div>
        <button class="close-btn" (click)="active.dismiss()" aria-label="Close">
          <tabler-icon [icon]="icons.x" [size]="16" />
        </button>
      </div>

      <!-- Body -->
      <div class="modal-body-custom">
        @if (errorMsg()) {
          <div class="error-banner mb-3">{{ errorMsg() }}</div>
        }

        <div class="form-grid">

          <div class="input-grp">
            <label class="input-l">{{ 'userForm.nameLabel' | transloco }}</label>
            <input class="input form-control"
                   [ngModel]="name()" (ngModelChange)="name.set($event)"
                   [placeholder]="'userForm.namePlaceholder' | transloco" />
          </div>

          <div class="input-grp">
            <label class="input-l">{{ 'userForm.emailLabel' | transloco }}</label>
            <input class="input form-control" type="email"
                   [ngModel]="email()" (ngModelChange)="email.set($event)"
                   [placeholder]="'userForm.emailPlaceholder' | transloco" />
          </div>

          @if (mode === 'create') {
  <div class="input-grp">
  <label class="input-l">{{ 'userForm.passwordLabel' | transloco }}</label>
  <input class="input form-control" type="text"
         [ngModel]="password()" (ngModelChange)="password.set($event)"
         [placeholder]="'userForm.passwordPlaceholder' | transloco" />
</div>
}

          @if (mode === 'edit') {
  <div class="input-grp" style="grid-column: span 2;">
  <label class="input-l">{{ 'userForm.resetPasswordLabel' | transloco }}</label>
  <input class="input form-control" type="text"
         [ngModel]="password()" (ngModelChange)="password.set($event)"
         [placeholder]="'userForm.resetPasswordPlaceholder' | transloco" />
  <small style="display:block;margin-top:5px;font-size:11px;color:var(--text-muted)">
    {{ 'userForm.resetPasswordHint' | transloco }}
  </small>
</div>
}

          <div class="input-grp">
            <label class="input-l">{{ 'userForm.roleLabel' | transloco }}</label>
            <select class="input form-control"
                    [ngModel]="role()" (ngModelChange)="role.set($event)">
              @for (r of roles; track r) {
                <option [value]="r">{{ r }}</option>
              }
            </select>
          </div>

          <!-- <div class="input-grp">
            <label class="input-l">Status</label>
            <select class="input form-control"
                    [ngModel]="status()" (ngModelChange)="status.set($event)">
              @for (s of statuses; track s) {
                <option [value]="s">{{ s }}</option>
              }
            </select>
          </div> -->

        </div>
      </div>

      <!-- Footer -->
      <div class="modal-foot d-flex justify-content-end gap-2">
        <button class="btn btn-ghost" (click)="active.dismiss()" [disabled]="isSaving()">
          {{ 'common.cancel' | transloco }}
        </button>
        <button class="btn btn-primary" (click)="save()" [disabled]="isSaving()">
          {{ isSaving() ? ('common.saving' | transloco) : (mode === 'create' ? ('userForm.createBtn' | transloco) : ('userForm.saveBtn' | transloco)) }}
        </button>
      </div>

    </div>
  `,
  styles: [`
    :host { display: block; }

    .modal-shell {
      background: var(--bg-page);
      border: 1px solid var(--border);
      border-radius: 14px;
      overflow: hidden;
    }

    .modal-head {
      padding: 18px 20px;
      border-bottom: 1px solid var(--border);
    }

    .head-icon {
      width: 36px; height: 36px;
      border-radius: 9px;
      background: linear-gradient(135deg, rgba(99,91,255,.2), rgba(124,58,237,.15));
      border: 1px solid rgba(99,91,255,.3);
      color: var(--text-accent);
    }

    .modal-title {
      font-size: 16px;
      font-weight: 600;
      color: var(--text-primary);
      margin: 0;
      letter-spacing: -0.3px;
    }

    .modal-sub {
      font-size: 11.5px;
      color: var(--text-secondary);
      margin: 1px 0 0;
    }

    .close-btn {
      width: 32px; height: 32px;
      border-radius: 7px;
      background: transparent;
      border: 1px solid var(--border);
      color: var(--text-muted);
      cursor: pointer;
      display: flex; align-items: center; justify-content: center;
      transition: all .2s;

      &:hover {
        background: rgba(239,68,68,.10);
        border-color: rgba(239,68,68,.30);
        color: #EF4444;
      }
    }

    .modal-body-custom {
      padding: 20px;
    }

    .form-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 14px;
    }

    .input-grp:first-child,
    .input-grp:nth-child(2) {
      grid-column: span 2;
    }

    .input-l {
      display: block;
      font-size: 11.5px;
      color: var(--text-secondary);
      font-weight: 600;
      margin-bottom: 6px;
      letter-spacing: 0.2px;
    }

    .input {
      height: 38px;
      background: var(--bg-input) !important;
      border: 1px solid var(--border) !important;
      border-radius: 8px !important;
      padding: 0 12px !important;
      font-size: 13px !important;
      color: var(--text-primary) !important;
      outline: none;
      transition: all .2s;
      font-family: inherit !important;
      width: 100%;

      &::placeholder { color: var(--text-muted); }

      &:focus {
        border-color: var(--brand-primary) !important;
        box-shadow: 0 0 0 3px rgba(99,91,255,.15) !important;
      }

      &[type='email'], &[type='text'] {
        height: 38px;
      }
    }

    select.input { cursor: pointer; }
    select.input option { background: #1e1e2e; color: #e2e8f0; }

    .error-banner {
      padding: 10px 14px;
      background: rgba(239,68,68,.12);
      border: 1px solid rgba(239,68,68,.30);
      border-radius: 8px;
      color: #FCA5A5;
      font-size: 12px;
    }

    .modal-foot {
      padding: 14px 20px;
      border-top: 1px solid var(--border);
      background: var(--bg-card);
    }
  `],
})
export class UserFormModal implements OnInit {
  // Passed in by the caller — 'create' opens a blank form, 'edit' pre-fills it
  @Input() mode: UserFormMode = 'create';
  @Input() user: UserRow | null = null;

  // ── Dependencies ──────────────────────────────────────────────────────────
  readonly active             = inject(NgbActiveModal);    // close/dismiss the modal programmatically
  private readonly iam        = inject(IamService);        // user CRUD API
  private readonly destroyRef = inject(DestroyRef);        // used to cancel subscriptions on destroy
  private readonly toast      = inject(ToastService);      // in-app notification toasts
  private readonly transloco  = inject(TranslocoService);  // i18n string translator

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    x: IconX,
    plus: IconUserPlus,
    check: IconUserCheck,
  };

  readonly roles    = ['Admin','Planner','Supervisor','Operator','Quality','Material','Maintenance','Finance','Auditor'];
  readonly statuses = ['Active','Inactive','Suspended'];

  // ── Form state signals ────────────────────────────────────────────────────
  readonly name     = signal('');
  readonly email    = signal('');
  readonly password = signal('');
  readonly role     = signal('Operator');
  readonly status   = signal('Active');
  readonly isSaving = signal(false);
  readonly errorMsg = signal('');

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  // Pre-fill form fields when editing an existing user
  ngOnInit(): void {
    if (this.mode === 'edit' && this.user) {
      this.name.set(this.user.name);
      this.email.set(this.user.email);
      this.role.set(this.user.role);
      this.status.set(this.user.status);
    }
  }

  save(): void 
  {
    if (!this.name() || !this.email()) {
      this.errorMsg.set(this.transloco.translate('userForm.errorRequired'));
      return;
    }

    if (this.mode === 'create' && !this.iam.validatePassword(this.password())) {
      this.errorMsg.set(this.transloco.translate('userForm.errorPassword'));
      return;
    }

    // Edit mode: password optional. If provided, validate it.
    const wantsPasswordReset = this.mode === 'edit' && this.password().trim().length > 0;
    if (wantsPasswordReset && !this.iam.validatePassword(this.password())) {
      this.errorMsg.set(this.transloco.translate('userForm.errorPassword'));
      return;
    }

    this.isSaving.set(true);
    this.errorMsg.set('');

    let req;
    if (this.mode === 'create') 
    {
      req = this.iam.createUser({ name: this.name(), email: this.email(), password: this.password(), role: this.role() });
    } 
    else if (wantsPasswordReset) {
      // Update details AND reset password together
      req = forkJoin([
        this.iam.updateUser(this.user!.userId, { name: this.name(), email: this.email(), role: this.role() }),
        this.iam.adminResetPassword(this.user!.userId, this.password()),
      ]);
    } else {
      req = this.iam.updateUser(this.user!.userId, { name: this.name(), email: this.email(), role: this.role() });
    }

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ // auto-unsubscribe on destroy
      next: () => {
        this.isSaving.set(false);
        this.toast.success(
          this.mode === 'create'
            ? this.transloco.translate('userForm.toastCreated', { name: this.name() })
            : this.transloco.translate('userForm.toastUpdated', { name: this.name() })
        );
        // Close with 'saved' so the parent list knows to refresh
        this.active.close('saved');
      },
      error: (err: any) => {
        this.isSaving.set(false);
        const msg = err?.error?.message ?? this.transloco.translate('userForm.toastError'); // fallback if null
        this.toast.error(msg);
      },
    });
  }
}
