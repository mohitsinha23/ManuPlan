import { Component, OnInit, signal, computed, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule }  from '@angular/forms';
import { InventoryService, LocationRow, CreateLocationDto } from '../inventory.service';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService }  from '../../../core/auth/auth.service';
import {
  TablerIconComponent,
  IconRefresh, IconAlertTriangle, IconSearch,
  IconMapPin, IconPlus,
} from '@tabler/icons-angular';
import { Card }  from '../../../shared/components/card/card';
import { Modal } from '../../../shared/components/modal/modal';
import { TranslocoModule } from '@jsverse/transloco';

// Internal form shape — separate from the DTO so the template can bind directly
interface NewLocForm {
  name:    string;
  type:    number;   // 0=Warehouse, 1=Store, 2=WorkCenter
  address: string;
  status:  number;   // 0=Active, 1=Inactive
}

@Component({
  selector:    'app-locations-page',
  standalone:  true,
  imports:     [CommonModule, FormsModule, TablerIconComponent, Card, Modal, TranslocoModule],
  templateUrl: './locations-page.html',
  styleUrl:    './locations-page.scss',
})
export class LocationsPage implements OnInit {
  private readonly svc        = inject(InventoryService); // provides location data and create method
  private readonly destroyRef = inject(DestroyRef);       // signals when this component is destroyed
  private readonly toast      = inject(ToastService);     // shows success/error notification toasts
  readonly auth               = inject(AuthService);      // provides the current user and role

  readonly icons = {
    refresh:  IconRefresh,
    alert:    IconAlertTriangle,
    search:   IconSearch,
    location: IconMapPin,
    plus:     IconPlus,
  };

  // Backend LocationType enum: 0=Warehouse, 1=Store, 2=WorkCenter
  readonly locationTypes = [
    { value: 0, label: 'Warehouse'   },
    { value: 1, label: 'Store'       },
    { value: 2, label: 'Work Center' },
  ];

  // ── State ────────────────────────────────────────────────────
  readonly allRows    = signal<LocationRow[]>([]); // full unfiltered list from the server
  readonly isLoading  = signal(true);              // shows the loading spinner
  readonly errorMsg   = signal('');                // non-empty means an error banner is shown
  readonly search     = signal('');                // text typed in the search box

  // Create modal
  readonly showCreate   = signal(false);                              // controls modal visibility
  readonly isCreating   = signal(false);                             // true while HTTP POST is in flight
  readonly newLocForm   = signal<NewLocForm>(this.emptyForm());      // bound to the modal form fields
  readonly createError  = signal('');                                // inline error inside the modal

  // ── Computed ─────────────────────────────────────────────────
  // filtered re-computes reactively whenever search changes
  readonly filtered = computed<LocationRow[]>(() => {
    const q = this.search().toLowerCase().trim();
    if (!q) return this.allRows();
    return this.allRows().filter(row =>
      `${row.name} ${row.typeLabel}`.toLowerCase().includes(q)
    );
  });

  // canCreate guards the "Add Location" button — only privileged roles see it
  readonly canCreate = computed(() => {
    const r = (this.auth.role() ?? '').toLowerCase(); // safe navigation if null
    return r === 'admin' || r === 'supervisor' || r === 'material';
  });

  // ── Lifecycle ─────────────────────────────────────────────────
  ngOnInit(): void { this.fetch(); }

  fetch(): void {
    this.isLoading.set(true);
    this.errorMsg.set('');
    this.svc.getLocations().pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: rows => {
        this.allRows.set(rows);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMsg.set('Failed to load locations. Check if the Inventory service is running.');
        this.isLoading.set(false);
      },
    });
  }

  // ── Create Modal ──────────────────────────────────────────────

  openCreate(): void {
    this.newLocForm.set(this.emptyForm()); // reset form to blank values
    this.createError.set('');
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.isCreating()) return; // prevent closing while a save is in flight
    this.showCreate.set(false);
  }

  isFormValid(): boolean {
    const f = this.newLocForm();
    return !!(f.name.trim() && (f.type === 0 || f.type === 1 || f.type === 2)); // converts to boolean
  }

  submitCreate(): void {
    if (!this.isFormValid() || this.isCreating()) return;

    const f = this.newLocForm();
    const dto: CreateLocationDto = {
      name:        f.name.trim(),
      type:        f.type,
      // addressJSON is optional — omit entirely when blank (backend rejects empty string)
      addressJSON: f.address.trim() ? f.address.trim() : undefined,
      status:      f.status,
    };

    this.isCreating.set(true);
    this.createError.set('');

    this.svc.createLocation(dto).pipe(
      takeUntilDestroyed(this.destroyRef) // auto-unsubscribe on destroy
    ).subscribe({
      next: () => {
        this.isCreating.set(false);
        this.showCreate.set(false);
        this.toast.success(`Location "${dto.name}" created successfully`);
        this.fetch(); // reload the list to include the new entry
      },
      error: (err: any) => {
        this.isCreating.set(false);
        const msg = err?.error?.message ?? err?.error?.title ?? 'Failed to create location'; // safe navigation if null
        this.createError.set(msg);
      },
    });
  }

  private emptyForm(): NewLocForm {
    return { name: '', type: 0, address: '', status: 0 };
  }

  // ── Helpers ──────────────────────────────────────────────────

  /** Map backend LocationType enum (0=Warehouse, 1=Store, 2=WorkCenter)
   *  to a CSS class for the location type badge. */
  locTypeClass(type: number | string): string {
    const n = Number(type);
    switch (isNaN(n) ? String(type).toLowerCase() : n) {
      case 0: case 'warehouse':   return 'type-fg';
      case 1: case 'store':       return 'type-comp';
      case 2: case 'workcenter':  return 'type-raw';
      default: return 'type-raw';
    }
  }

  // trackByLoc helps Angular avoid re-rendering unchanged rows
  trackByLoc(_: number, row: LocationRow): number { return row.locationID; }
}
