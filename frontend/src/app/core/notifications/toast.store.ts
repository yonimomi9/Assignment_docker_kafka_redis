import { DestroyRef, Injectable, inject, signal } from '@angular/core';

export type ToastSeverity = 'Info' | 'Warning' | 'Critical';

/** What a toast shows. The same fields as the "notification" event from the hub. */
export interface Toast {
  id: string;
  title: string;
  body: string;
  severity: ToastSeverity;
}

/** The most toasts on the screen at once. A new one beyond this pushes the oldest out. */
const MAX_VISIBLE = 5;

/**
 * How long a toast stays, in milliseconds; null = until the user closes it.
 * Info 5 s and Critical = stays are from the assignment. Warning is not in the assignment: 10 s is our own decision.
 */
const STAYS_FOR_MS: Record<ToastSeverity, number | null> = {
  Info: 5000,
  Warning: 10000,
  Critical: null,
};

/** The toasts that are on the screen now, newest first. Global: the toast shows on every page. */
@Injectable({ providedIn: 'root' })
export class ToastStore {
  private readonly _toasts = signal<Toast[]>([]);
  /** The close timers, by toast id. */
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();

  readonly toasts = this._toasts.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.clear());
  }

  show(toast: Toast): void {
    // The same message can arrive twice (Kafka delivers at least once). While the first is visible, ignore the copy.
    if (this._toasts().some((t) => t.id === toast.id)) {
      return;
    }

    const all = [toast, ...this._toasts()];
    for (const pushedOut of all.slice(MAX_VISIBLE)) {
      this.stopTimer(pushedOut.id);
    }
    this._toasts.set(all.slice(0, MAX_VISIBLE));

    const stayMs = STAYS_FOR_MS[toast.severity];
    if (stayMs !== null) {
      this.timers.set(toast.id, setTimeout(() => this.dismiss(toast.id), stayMs));
    }
  }

  dismiss(id: string): void {
    this.stopTimer(id);
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }

  /** Removes everything (on log out, so the next user does not see the previous user's toasts). */
  clear(): void {
    for (const timer of this.timers.values()) {
      clearTimeout(timer);
    }
    this.timers.clear();
    this._toasts.set([]);
  }

  private stopTimer(id: string): void {
    clearTimeout(this.timers.get(id));
    this.timers.delete(id);
  }
}
