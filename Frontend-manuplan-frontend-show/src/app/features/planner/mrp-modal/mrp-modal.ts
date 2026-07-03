import {
  Component, inject, Output, EventEmitter, signal, OnInit
} from '@angular/core';
import { FormsModule }    from '@angular/forms';
import { HttpClient }     from '@angular/common/http';
import { environment }    from '../../../../environments/environment';
import {
  IconRefresh, IconX, IconPackage,
  IconCalendarDue, IconCalendar,
  IconPlayerPlay, IconLock, IconInfoCircle,
  TablerIconComponent,
} from '@tabler/icons-angular';
import { TranslocoModule } from '@jsverse/transloco';

// Minimal product shape needed for the product dropdown
interface ProductOption {
  productID: string;
  title:     string;
  sku:       string;
}

// Standalone modal component — emits 'success' after a successful MRP run
@Component({
  selector:    'app-mrp-modal',
  standalone:  true,
  imports:     [FormsModule, TablerIconComponent, TranslocoModule],
  templateUrl: './mrp-modal.html',
  styleUrl:    './mrp-modal.scss',
})
export class MrpModal implements OnInit {

  // Parent listens to these to close the modal and refresh data
  @Output() closed  = new EventEmitter<void>();
  @Output() success = new EventEmitter<void>();

  private readonly http = inject(HttpClient); // inject provides HTTP client for MRP POST
  private readonly api  = environment.api;   // base URL segments from environment config

  // Icons
  readonly iconRefresh = IconRefresh;
  readonly iconX       = IconX;
  readonly iconPackage = IconPackage;
  readonly iconCalDue  = IconCalendarDue;
  readonly iconCal     = IconCalendar;
  readonly iconPlay    = IconPlayerPlay;
  readonly iconLock    = IconLock;
  readonly iconInfo    = IconInfoCircle;

  // ── State ────────────────────────────────────────────────────
  readonly products = signal<ProductOption[]>([]); // loaded on init for the dropdown
  readonly running  = signal(false);               // true while MRP POST is in flight
  readonly error    = signal<string | null>(null); // inline error message

  // ── Form fields ──────────────────────────────────────────────
  // Quantity removed; backend derives qty from MPS demand
  selectedProductID = '';
  requiredDate      = this.defaultDate(); // pre-filled to 4 months from today

  ngOnInit(): void {
    this.loadProducts();
  }

  // Fetches finished-goods products for the dropdown — component/raw products excluded
  private loadProducts(): void {
    this.http.get<any>(`${this.api.products}/all`).subscribe({
      next: res => {
        const data = Array.isArray(res) ? res : (res?.Data ?? res?.data ?? []);
        this.products.set(
          data
            .filter((p: any) => {
              const t = (p.productType ?? p.ProductType ?? '').toString().toLowerCase();
              return t === 'finished' || t === '0' || t === 'component' || t === '1';
            })
            .map((p: any) => ({
              productID: p.productID,
              title:     p.title || p.sku,
              sku:       p.sku,
            }))
        );
      },
      error: () => this.products.set([]),
    });
  }

  // Block close while an MRP run is in progress
  onClose(): void {
    if (this.running()) return;
    this.closed.emit();
  }

  onRun(): void {
    this.error.set(null);

    if (!this.selectedProductID) {
      this.error.set('Please select a product.');
      return;
    }
    if (!this.requiredDate) {
      this.error.set('Please select a required date.');
      return;
    }

    // Build parametersJSON — only productID + requiredDate as per backend
    const parameters = {
      productID:    this.selectedProductID,
      requiredDate: `${this.requiredDate}T00:00:00`,
    };

    // Backend expects parametersJSON as a serialized string, not an inline object
    const payload = {
      parametersJSON: JSON.stringify(parameters),
    };

    this.running.set(true);

    this.http.post(`${this.api.planning}/MRP/RunMRP`, payload).subscribe({
      next: () => {
        this.running.set(false);
        // Emit success first so parent can reload data before closing
        this.success.emit();
        this.closed.emit();
      },
      error: err => {
        this.running.set(false);
        this.error.set(
          err?.error?.message ?? 'MRP run failed. Please try again.'
        );
      },
    });
  }

  // Default required date = 4 months from today (reasonable planning horizon)
  private defaultDate(): string {
    const d = new Date();
    d.setMonth(d.getMonth() + 4);
    return d.toISOString().slice(0, 10);
  }

  onBackdropClick(e: MouseEvent): void {
    if ((e.target as HTMLElement).classList.contains('mrp-overlay')) {
      this.onClose();
    }
  }
}
