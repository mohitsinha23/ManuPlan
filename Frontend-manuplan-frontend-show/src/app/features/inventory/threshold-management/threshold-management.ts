import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  InventoryService, LotThresholdDto, CreateLotThresholdDto, StockRow, ProductDropdownDto,
} from '../inventory.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TablerIconComponent,
  IconRefresh, IconPlus, IconEdit, IconTrash, IconX,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';

// Threshold applies only to Raw Material Store — the one location that drives reorder decisions
// LocationID is resolved dynamically from loaded stock data (never hardcoded — SQL identity starts at 1)

@Component({
  selector: 'app-threshold-management',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, TablerIconComponent, Card, Modal],
  templateUrl: './threshold-management.html',
  styleUrl:    './threshold-management.scss',
})
export class ThresholdManagement implements OnInit {
  private readonly svc        = inject(InventoryService); // provides threshold data and CRUD methods
  private readonly destroyRef = inject(DestroyRef);       // signals when this component is destroyed
  private readonly fb         = inject(FormBuilder);      // helper to build reactive form groups
  private readonly auth       = inject(AuthService);      // provides the current user (needed for createdBy)
  private readonly toast      = inject(ToastService);     // shows success/error notification toasts

  readonly icons = { refresh: IconRefresh, plus: IconPlus, edit: IconEdit, trash: IconTrash, x: IconX };

  // ── Page state ───────────────────────────────────────────────
  readonly isLoading     = signal(true);                      // shows the main table loading spinner
  readonly isLoadingForm = signal(true);                      // shows the modal dropdown loading spinner
  readonly isSaving      = signal(false);                     // true while an HTTP save is in flight
  readonly errorMsg      = signal('');                        // non-empty means error banner is shown
  readonly thresholds    = signal<LotThresholdDto[]>([]);     // full list of active thresholds
  readonly showModal     = signal(false);                     // controls create/edit modal visibility
  readonly isEditing     = signal(false);                     // true = edit mode, false = create mode
  readonly editingId     = signal<number | null>(null);       // ID of the threshold being edited

  // ── Form data — raw materials + stock at Raw Material Store ──
  readonly rawMaterials        = signal<ProductDropdownDto[]>([]); // product dropdown options
  readonly rawMaterialStock    = signal<StockRow[]>([]);           // stock filtered to Raw Material Store
  readonly rawMaterialLocationId = signal<number | null>(null);   // actual DB locationID of Raw Material Store
  readonly selectedProductId   = signal('');                      // currently chosen product in the form

  // Products that actually have inventory records at Raw Material Store
  readonly availableProducts = computed(() => this.rawMaterials());

  // Unique lots for the selected product at Raw Material Store
  readonly availableLots = computed(() => {
    const pid = this.selectedProductId();
    if (!pid) return [];
    return [...new Set(
      this.rawMaterialStock()
        .filter(s => s.productID.toLowerCase() === pid.toLowerCase())
        .map(s => s.lotNumber)
        .filter(l => l && l !== '—'), // exclude placeholder '—' values
    )];
  });

  readonly formGroup: FormGroup; // reactive form — declared here so it can be built in the constructor

  constructor() {
    // Build form once; reset/patchValue used later for open/edit scenarios
    this.formGroup = this.fb.group({
      productID:         ['', Validators.required],
      lotBatch:          ['', Validators.required],
      thresholdQuantity: [null as number | null, [Validators.required, Validators.min(1)]],
    });
  }

  ngOnInit(): void {
    this.loadFormData(); // load dropdowns in parallel with the threshold list
    this.fetch();
  }

  // ── Data loading ─────────────────────────────────────────────

  loadFormData(): void {
    this.isLoadingForm.set(true);
    // forkJoin waits for both requests to complete before proceeding
    forkJoin({ materials: this.svc.getRawMaterials(), stock: this.svc.getStock() })
      .pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
      .subscribe({
        next: ({ materials, stock }) => {
          this.rawMaterials.set(materials);
          // Filter by name — matches backend logic (contains "Raw Material", case-insensitive)
          const rawMatStock = stock.filter(s =>
            s.locationName.toLowerCase().includes('raw material'));
          this.rawMaterialStock.set(rawMatStock);
          // Capture the real DB locationID from the first matching row for use in the create payload
          if (rawMatStock.length > 0) {
            this.rawMaterialLocationId.set(rawMatStock[0].locationID);
          }
          this.isLoadingForm.set(false);
        },
        error: () => { this.isLoadingForm.set(false); },
      });
  }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getLotThresholds()
      .pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
      .subscribe({
        next: (list) => { this.thresholds.set(list); this.isLoading.set(false); },
        error: () => {
          this.errorMsg.set('Failed to load thresholds. Check if the Inventory service is running.');
          this.isLoading.set(false);
        },
      });
  }

  // ── Modal helpers ────────────────────────────────────────────

  onProductChange(productId: string): void {
    this.selectedProductId.set(productId);
    this.formGroup.get('lotBatch')?.setValue(''); // safe navigation if null — clears the lot field
    const lots = this.availableLots();
    // Auto-select the only lot when there is exactly one — saves a click
    if (lots.length === 1) {
      this.formGroup.get('lotBatch')?.setValue(lots[0]); // safe navigation if null
    }
  }

  openCreateModal(): void {
    this.isEditing.set(false);
    this.editingId.set(null);
    this.selectedProductId.set('');
    this.formGroup.reset({ productID: '', lotBatch: '', thresholdQuantity: null });
    this.formGroup.enable(); // ensure all fields are editable (may have been disabled in edit mode)
    this.showModal.set(true);
  }

  openEditModal(threshold: LotThresholdDto): void {
    this.isEditing.set(true);
    this.editingId.set(threshold.thresholdID);
    this.selectedProductId.set(threshold.productID);
    this.formGroup.patchValue({
      productID:         threshold.productID,
      lotBatch:          threshold.lotBatch,
      thresholdQuantity: threshold.thresholdQuantity,
    });
    // productID + lotBatch form the unique key — only quantity is editable on update
    this.formGroup.get('productID')?.disable(); // safe navigation if null
    this.formGroup.get('lotBatch')?.disable();  // safe navigation if null
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
    this.isEditing.set(false);
    this.editingId.set(null);
    this.selectedProductId.set('');
    this.formGroup.reset();
    this.formGroup.enable(); // re-enable all fields so the next openCreateModal() starts fresh
  }

  // ── Save ─────────────────────────────────────────────────────

  saveThreshold(): void {
    if (this.formGroup.invalid) return;
    this.isSaving.set(true);

    if (this.isEditing() && this.editingId() !== null) {
      // Update path — only thresholdQuantity can change (productID/lotBatch are disabled)
      this.svc.updateLotThreshold(this.editingId()!, {
        thresholdQuantity: this.formGroup.get('thresholdQuantity')!.value, // safe navigation if null
        isActive: true,
      })
        .pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
        .subscribe({
          next: () => {
            this.toast.success('Threshold updated successfully');
            this.isSaving.set(false);
            this.closeModal();
            this.fetch();
          },
          error: () => { this.toast.error('Failed to update threshold'); this.isSaving.set(false); },
        });
    } else {
      // Create path — build the full payload including location and current user
      const payload: CreateLotThresholdDto = {
        productID:         this.formGroup.get('productID')!.value,          // safe navigation if null
        locationID:        this.rawMaterialLocationId() ?? 0,
        lotBatch:          this.formGroup.get('lotBatch')!.value,            // safe navigation if null
        thresholdQuantity: this.formGroup.get('thresholdQuantity')!.value,  // safe navigation if null
        createdBy:         this.auth.user()?.userId ?? '',                  // safe navigation if null; fallback if null
      };
      this.svc.createLotThreshold(payload)
        .pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
        .subscribe({
          next: () => {
            this.toast.success('Threshold created successfully');
            this.isSaving.set(false);
            this.closeModal();
            this.fetch();
          },
          error: () => { this.toast.error('Failed to create threshold'); this.isSaving.set(false); },
        });
    }
  }

  deleteThreshold(id: number): void {
    if (!confirm('Delete this threshold? This cannot be undone.')) return;
    this.svc.deleteLotThreshold(id)
      .pipe(takeUntilDestroyed(this.destroyRef)) // auto-unsubscribe on destroy
      .subscribe({
        next: () => { this.toast.success('Threshold deleted'); this.fetch(); },
        error: () => { this.toast.error('Failed to delete threshold'); },
      });
  }

  // ── Display helpers ──────────────────────────────────────────

  // Resolves a product UUID to a human-readable "Name (SKU)" label for the table
  productName(productId: string): string {
    const m = this.rawMaterials().find(x => x.productID.toLowerCase() === productId.toLowerCase());
    return m ? `${m.title} (${m.sku})` : productId.slice(0, 8) + '…'; // truncate GUID if product not found
  }
}
