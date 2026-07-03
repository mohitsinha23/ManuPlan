import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { QualityService, PlanRow, CreatePlanDto } from '../quality.service';
import { WorkExecutionService, ProductLookupDto } from '../../../core/services/work-execution.service';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch,
  IconShieldCheck, IconPlus,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// Local form shape used in the create plan modal
interface PlanForm {
  productID:     string;
  stage:         string;
  name:          string;
  description:   string;
  sampleSize:    number | null;
  passThreshold: number | null;
}

@Component({
  selector:    'app-inspection-plans-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './inspection-plans-page.html',
  styleUrl:    './inspection-plans-page.scss',
})
export class InspectionPlansPage implements OnInit {
  // ── Dependencies ──────────────────────────────────────────────────────────
  private readonly svc        = inject(QualityService);         // quality data API
  private readonly weSvc      = inject(WorkExecutionService);   // product lookup for dropdown
  private readonly destroyRef = inject(DestroyRef);             // used to cancel subscriptions on destroy
  private readonly toast      = inject(ToastService);           // in-app notification toasts
  readonly auth               = inject(AuthService);            // current user role

  // Product list used to resolve productID → name in the create form dropdown
  readonly products = signal<ProductLookupDto[]>([]);

  // ── Icons ─────────────────────────────────────────────────────────────────
  readonly icons = {
    refresh: IconRefresh,
    alert:   IconAlertTriangle,
    search:  IconSearch,
    plans:   IconShieldCheck,
    plus:    IconPlus,
  };

  // ── State signals ─────────────────────────────────────────────────────────
  readonly allRows   = signal<PlanRow[]>([]);
  readonly isLoading = signal(true);
  readonly errorMsg  = signal('');
  readonly search    = signal('');
  readonly statusFilter = signal<string>('All');

  // ── Modal state signals ───────────────────────────────────────────────────
  readonly showCreate  = signal(false);
  readonly isCreating  = signal(false);
  readonly planForm    = signal<PlanForm>(this.emptyForm());
  readonly createError = signal('');

  // ── Computed ──────────────────────────────────────────────────────────────
  readonly filtered = computed<PlanRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.statusFilter();
    return this.allRows().filter(row => {
      if (s !== 'All' && row.status.toLowerCase() !== s.toLowerCase()) return false;
      if (q && !`${row.name} ${row.productID} ${row.shortPid}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  // Only Admin, Quality, and Supervisor roles may create inspection plans
  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase();
    return r === 'admin' || r === 'quality' || r === 'supervisor';
  });

  readonly activeCount = computed(() =>
    this.allRows().filter(p => p.status.toLowerCase() === 'active').length
  );

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.fetch();
    // Load product list for the create form dropdown
    this.weSvc.getProductsForWO().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({ next: list => this.products.set(list) });
  }

  // ── Data fetching ─────────────────────────────────────────────────────────
  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getPlans().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => { this.allRows.set(rows); this.isLoading.set(false); },
      error: () => {
        this.errorMsg.set('Failed to load inspection plans. Check if the Quality service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Create Modal ──────────────────────────────────────────────────────────

  openCreate(): void {
    this.planForm.set(this.emptyForm());
    this.createError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isCreating()) return;
    this.showCreate.set(false);
  }

  isFormValid(): boolean {
    const f = this.planForm();
    return !!(f.productID.trim() && f.name.trim() &&
              f.sampleSize && f.sampleSize > 0 &&
              f.passThreshold && f.passThreshold > 0 && f.passThreshold <= 100);
  }

  submitCreate(): void {
    if (!this.isFormValid() || this.isCreating()) return;
    const f = this.planForm();
    const dto: CreatePlanDto = {
      productID:     f.productID.trim(),
      stage:         f.stage,
      name:          f.name.trim(),
      description:   f.description || undefined,
      sampleSize:    f.sampleSize!,
      passThreshold: f.passThreshold!,
      createdByFK:   this.auth.user()?.userId,   // safe navigation if null
    };

    this.isCreating.set(true);
    this.createError.set('');

    this.svc.createPlan(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isCreating.set(false);
        this.showCreate.set(false);
        this.toast.success(`Inspection plan "${dto.name}" created`);
        this.fetch();
      },
      error: (err: any) => {
        this.isCreating.set(false);
        this.createError.set(err?.error?.message ?? err?.error?.title ?? 'Failed to create plan'); // fallback if null
      },
    });
  }

  // Stage controls which point in production the inspection runs (Incoming / InProcess / Final)
  readonly stages = ['Incoming', 'InProcess', 'Final'];

  private emptyForm(): PlanForm {
    return { productID: '', stage: 'Final', name: '', description: '', sampleSize: null, passThreshold: 95 };
  }

  trackByPlan(_: number, row: PlanRow): string { return row.planID; }
}
