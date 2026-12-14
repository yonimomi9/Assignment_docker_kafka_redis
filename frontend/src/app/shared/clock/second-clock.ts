import { DestroyRef, Injectable, inject, signal } from '@angular/core';

/**
 * One clock for a whole screen part: a `now` signal that changes once per second, driven by ONE timer.
 * Everything that shows a countdown reads this one signal, so there is never one timer per row.
 *
 * Not providedIn root: the component that needs it provides it, so the clock lives and dies with that
 * component. It runs only between start() and stop(), and it always stops when its owner is destroyed.
 */
@Injectable()
export class SecondClock {
  private readonly _now = signal(Date.now());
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
    this._now.set(Date.now());
    this.timer = setInterval(() => this._now.set(Date.now()), 1000);
  }

  stop(): void {
    clearInterval(this.timer);
    this.timer = undefined;
  }
}
