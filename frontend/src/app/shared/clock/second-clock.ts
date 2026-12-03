import { DestroyRef, Injectable, InjectionToken, inject, signal } from '@angular/core';

/** Where "now" comes from, in milliseconds. Tests replace it, so they never depend on the real time. */
export const NOW_MS = new InjectionToken<() => number>('NOW_MS', {
  providedIn: 'root',
  factory: () => () => Date.now(),
});

/**
 * One clock for a whole screen part: a `now` signal that changes once per second, driven by ONE timer.
 * Everything that shows a countdown reads this one signal, so there is never one timer per row.
 *
 * Not providedIn root: the component that needs it provides it, so the clock lives and dies with that
 * component. It runs only between start() and stop(), and it always stops when its owner is destroyed.
 */
@Injectable()
export class SecondClock {
  private readonly nowMs = inject(NOW_MS);
  private readonly _now = signal(this.nowMs());
  private timer?: ReturnType<typeof setInterval>;

  /** The current time in milliseconds, updated about once per second while the clock runs. */
  readonly now = this._now.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stop());
  }

  /** Starts the timer. Calling it again while it runs does nothing, so there is never a second timer. */
  start(): void {
    if (this.timer !== undefined) {
      return;
    }
    this._now.set(this.nowMs());
    this.timer = setInterval(() => this._now.set(this.nowMs()), 1000);
  }

  stop(): void {
    clearInterval(this.timer);
    this.timer = undefined;
  }
}
