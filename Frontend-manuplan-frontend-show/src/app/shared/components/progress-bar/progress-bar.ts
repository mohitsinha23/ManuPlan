import {
  Component, Input, AfterViewInit, OnChanges,
  ViewChild, ElementRef, Renderer2, inject, NgZone
} from '@angular/core';

@Component({
  selector:    'app-progress-bar',
  standalone:  true,
  imports:     [],
  templateUrl: './progress-bar.html',
  styleUrl:    './progress-bar.scss',
})
export class ProgressBar implements AfterViewInit, OnChanges {

  // ── Inputs ────────────────────────────────────────────────
  @Input() value: number      = 0;    // numeric percentage 0–100
  @Input() label?: string;             // optional left-side label text
  @Input() showValue: boolean = true;  // whether to display the right-side percentage/text
  // Override the displayed text — e.g. pass "3 / 12 ops" instead of the default "25%".
  @Input() displayValue?: string;

  // ── Template refs ─────────────────────────────────────────
  @ViewChild('fill') fillRef!: ElementRef<HTMLElement>; // reference to the animated fill <div>

  // ── Dependencies ─────────────────────────────────────────
  private readonly renderer = inject(Renderer2);  // safely sets DOM styles without direct DOM access
  // DOM manipulation runs outside Angular's zone to avoid triggering unnecessary change detection.
  private readonly zone     = inject(NgZone); // lets code run outside Angular's change-detection loop
  // Guards against calling playAnimation before the view is initialised.
  private viewReady         = false;

  // ── Computed properties ───────────────────────────────────
  // Gradient colour shifts from green → blue → amber → red as capacity utilisation rises.
  get gradient(): string {
    if (this.value > 80) return 'linear-gradient(90deg,#FF6B6B,#FFA500)'; // red — overloaded
    if (this.value > 60) return 'linear-gradient(90deg,#FBBF24,#F59E0B)'; // amber — high
    if (this.value > 40) return 'linear-gradient(90deg,#635BFF,#00D4FF)'; // blue — moderate
    if (this.value > 20) return 'linear-gradient(90deg,#10B981,#00D4FF)'; // teal — normal
    return                      'linear-gradient(90deg,#10B981,#00FFAA)'; // green — low
  }

  get rightLabel(): string {
    return this.displayValue ?? `${this.value}%`; // fallback if null
  }

  // ── Lifecycle hooks ───────────────────────────────────────
  ngAfterViewInit(): void {
    this.viewReady = true; // view is now safe to manipulate
    this.playAnimation();
  }

  // Re-run the fill animation whenever the value input changes.
  ngOnChanges(): void {
    if (this.viewReady) this.playAnimation(); // skip if view not yet initialised
  }

  // ── Animation ─────────────────────────────────────────────
  // Three-phase spring animation: reset → overshoot to 100% → settle at real value.
  playAnimation(): void {
    const clamped = Math.min(100, Math.max(0, this.value)); // clamp to [0, 100]
    const el      = this.fillRef.nativeElement;

    this.zone.runOutsideAngular(() => { // avoid triggering Angular's change detection on every frame

      // Step 1 — reset to 0 instantly, no transition
      this.renderer.setStyle(el, 'transition', 'none');
      this.renderer.setStyle(el, 'width',      '0%');
      this.renderer.setStyle(el, 'background', this.gradient);

      // Step 2 — 50ms: fill to 100% (overshoot)
      setTimeout(() => {
        this.renderer.setStyle(
          el,
          'transition',
          'width 0.9s cubic-bezier(.4,0,.2,1) 0s'
        );
        this.renderer.setStyle(el, 'width', '100%');

        // Step 3 — after overshoot completes: spring back to real value
        setTimeout(() => {
          this.renderer.setStyle(
            el,
            'transition',
            'width 0.7s cubic-bezier(.34,1.56,.64,1) 0s' // spring easing
          );
          this.renderer.setStyle(el, 'width', `${clamped}%`);
        }, 950); // wait for the overshoot animation to finish

      }, 50); // tiny delay so the browser applies the width:0 reset before animating
    });
  }
}
