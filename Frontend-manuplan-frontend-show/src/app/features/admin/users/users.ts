import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { IamService, UserRow } from '../../../core/services/iam.service';
import {
  TablerIconComponent,
  IconUsers, IconSearch, IconPlus, IconTrash, IconPencil,
  IconFilter, IconRefresh, IconChevronDown, IconCheck,
} from '@tabler/icons-angular';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { UserFormModal } from './user-form-modal';
import { ToastService } from '../../../core/toast/toast.service';
import { Pill, PillVariant } from '../../../shared/components/pill/pill';
import { Card } from '../../../shared/components/card/card';
import { ConfirmService } from '../../../core/confirm/confirm.service';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
export type { UserRow };

type RoleName    = 'Admin' | 'Planner' | 'Supervisor' | 'Operator' | 'Quality' | 'Material' | 'Maintenance' | 'Finance' | 'Auditor';
type StatusName  = 'Active' | 'Inactive' | 'Suspended';
type RoleFilter  = 'All' | RoleName;
type StatusFilter = 'All' | StatusName;
// Tracks which cell is currently open for inline editing
type EditField   = { userId: string; field: 'status' | 'role' } | null;

@Component({
  selector: 'app-users',
  standalone: true,
  templateUrl: './users.html',
  styleUrl: './users.scss',
  imports: [CommonModule, DatePipe, FormsModule, TablerIconComponent, Pill, Card,TranslocoModule],
})
export class Users implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly iam        = inject(IamService);        // user CRUD API
  private readonly destroyRef = inject(DestroyRef);        // used to cancel subscriptions on destroy
  private readonly modal      = inject(NgbModal);          // Bootstrap modal launcher
  private readonly toast      = inject(ToastService);      // in-app notification toasts
  private readonly confirm    = inject(ConfirmService);    // modal confirmation dialogs
  private readonly transloco  = inject(TranslocoService);  // i18n string translator
  readonly auth               = inject(AuthService);       // current user & role

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    users: IconUsers, search: IconSearch, plus: IconPlus,
    edit: IconPencil, trash: IconTrash, filter: IconFilter, refresh: IconRefresh,
    chevron: IconChevronDown, check: IconCheck,
  };

  // ── Data signals ──────────────────────────────────────────────────────────
  readonly users     = signal<UserRow[]>([]);  // full user list from API
  readonly isLoading = signal(true);
  readonly errorMsg  = signal('');

  // ── Filter signals ────────────────────────────────────────────────────────
  readonly search       = signal('');
  readonly roleFilter   = signal<RoleFilter>('All');
  readonly statusFilter = signal<StatusFilter>('All');

  // ── Inline-edit dropdown state ────────────────────────────────────────────
  readonly editing    = signal<EditField>(null);
  readonly editingDir = signal<'down' | 'up'>('down');
  // Position in viewport coords so the dropdown doesn't get clipped by overflow:hidden parents
  readonly menuPos    = signal<{ top: number; left: number } | null>(null);

  readonly roles: RoleFilter[]      = ['All','Admin','Planner','Supervisor','Operator','Quality','Material','Maintenance','Finance','Auditor'];
  readonly statuses: StatusFilter[] = ['All','Active','Inactive','Suspended'];

  readonly roleOptions: RoleName[]     = ['Admin','Planner','Supervisor','Operator','Quality','Material','Maintenance','Finance','Auditor'];
  readonly statusOptions: StatusName[] = ['Active','Inactive','Suspended'];

  // Client-side filter derived from the full user list and current filter signals
  readonly filtered = computed<UserRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const r = this.roleFilter();
    const s = this.statusFilter();
    return this.users().filter(u => {
      if (q && !`${u.name} ${u.email}`.toLowerCase().includes(q)) return false;
      if (r !== 'All' && u.role !== r)   return false;
      if (s !== 'All' && u.status !== s) return false;
      return true;
    });
  });

  readonly totalCount  = computed(() => this.users().length);
  readonly activeCount = computed(() => this.users().filter(u => u.status === 'Active').length);

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetchUsers();
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  fetchUsers(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.iam.getUsers().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: data => {
        this.users.set(data);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load users. Check backend is running.');
        this.isLoading.set(false);
      },
    });
  }

  initials(name: string)      { return this.iam.initials(name); }
  statusVariant(status: string): PillVariant { return this.iam.statusVariant(status) as PillVariant; }

  // ── Inline edit toggles ───────────────────────────────────────────────────

  // Opens a position:fixed dropdown anchored to the clicked cell; flips up if near viewport bottom
  toggleEdit(userId: string, field: 'status' | 'role', event: MouseEvent): void {
    const cur = this.editing();
    if (cur && cur.userId === userId && cur.field === field) {
      this.editing.set(null);
      this.menuPos.set(null);
      return;
    }

    // Compute viewport-relative coords for position:fixed menu
    const trigger    = event.currentTarget as HTMLElement;
    const rect       = trigger.getBoundingClientRect();
    const menuHeight = field === 'role' ? 320 : 180;
    const spaceBelow = window.innerHeight - rect.bottom - 16;
    const spaceAbove = rect.top - 16;

    const openUp =
      spaceBelow < Math.min(menuHeight, 220) && spaceAbove > spaceBelow;

    this.editingDir.set(openUp ? 'up' : 'down');
    this.menuPos.set({
      top:  openUp ? rect.top - 6 : rect.bottom + 6,
      left: rect.left,
    });
    this.editing.set({ userId, field });
  }

  isEditing(userId: string, field: 'status' | 'role'): boolean {
    const e = this.editing();
    return !!e && e.userId === userId && e.field === field; // converts to boolean
  }

  closeEdit(): void {
    this.editing.set(null);
    this.menuPos.set(null);
  }

  // ── PATCH status ──────────────────────────────────────────────────────────
  changeStatus(u: UserRow, newStatus: StatusName): void {
    if (newStatus === u.status) { this.editing.set(null); return; }
    this.iam.updateUserStatus(u.userId, newStatus).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(this.transloco.translate('users.toast.statusUpdated', { name: u.name }));
        this.editing.set(null);
        this.fetchUsers();
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message ?? 'Failed to update status'); // safe navigation if null
        this.editing.set(null);
      },
    });
  }

  // ── PATCH role ────────────────────────────────────────────────────────────
  changeRole(u: UserRow, newRole: RoleName): void {
    if (newRole === u.role) { this.editing.set(null); return; }
    this.iam.updateUserRole(u.userId, newRole).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(this.transloco.translate('users.toast.roleUpdated', { name: u.name }));
        this.editing.set(null);
        this.fetchUsers();
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message ?? 'Failed to update role'); // fallback if null
        this.editing.set(null);
      },
    });
  }

  onCreate(): void 
  {
    const ref = this.modal.open(UserFormModal, {
      centered: true, size: 'md', backdrop: 'static',
      windowClass: 'manuplan-modal',
    });
    ref.componentInstance.mode = 'create';
    ref.result.then(r => { if (r === 'saved') this.fetchUsers(); }, () => {});
  }

  onEdit(u: UserRow): void {
    const ref = this.modal.open(UserFormModal, {
      centered: true, size: 'md', backdrop: 'static',
      windowClass: 'manuplan-modal',
    });
    ref.componentInstance.mode = 'edit';
    ref.componentInstance.user = u;
    ref.result.then(r => { if (r === 'saved') this.fetchUsers(); }, () => {});
  }

  async onDelete(u: UserRow): Promise<void> {
    const ok = await this.confirm.ask({
      title:        this.transloco.translate('users.deleteConfirm.title'),
      message:      this.transloco.translate('users.deleteConfirm.message'),
      danger:       true,
      confirmLabel: this.transloco.translate('users.deleteConfirm.confirmLabel'),
    });
    if (!ok) return;

    this.iam.deleteUser(u.userId).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.toast.success(this.transloco.translate('users.toast.deleted', { name: u.name }));
        this.fetchUsers();
      },
      error: () => this.toast.error(this.transloco.translate('users.toast.deleteFailed')),
    });
  }
}
