import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { NotificationInput, NotificationItem } from './notification.model';
import { NotificationsService } from './notifications.service';

/** State of the Notifications screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class NotificationsStore {
  private readonly service = inject(NotificationsService);

  private readonly _sending = signal(false);
  private readonly _success = signal<string | null>(null);
  private readonly _error = signal<string | null>(null);

  private readonly _items = signal<NotificationItem[]>([]);
  private readonly _loading = signal(false);
  /** False until the first answer (or error) arrives, so "No messages yet" is not shown before anyone asked. */
  private readonly _loaded = signal(false);
  private readonly _loadError = signal<string | null>(null);

  /** The list call in progress, cancelled when the page closes. */
  private current?: Subscription;

  /** True while the request runs (the button is disabled). */
  readonly sending = this._sending.asReadonly();
  readonly success = this._success.asReadonly();
  readonly error = this._error.asReadonly();

  readonly items = this._items.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly loaded = this._loaded.asReadonly();
  readonly loadError = this._loadError.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.current?.unsubscribe());
  }

  /** Sends one notification. On success onDone runs (the page clears the form). On failure the form stays as it is. */
  send(input: NotificationInput, onDone: () => void): void {
    if (this._sending()) {
      return;
    }
    this._sending.set(true);
    this._success.set(null);
    this._error.set(null);

    this.service.send(input).subscribe({
      next: () => {
        this._sending.set(false);
        this._success.set('Notification sent.');
        onDone();
      },
      error: (error: unknown) => {
        this._sending.set(false);
        this._error.set(this.describe(error));
      },
    });
  }

  /** Loads the stored list (the "Show messages" button). Does nothing while a load is already running. */
  load(): void {
    if (this._loading()) {
      return;
    }
    this._loading.set(true);
    this._loadError.set(null);

    this.current = this.service.getLatest().subscribe({
      next: (items) => {
        this._items.set(items);
        this._loaded.set(true);
        this._loading.set(false);
      },
      error: (error: unknown) => {
        // An old list next to an error would look current, so it is cleared.
        this._items.set([]);
        this._loadError.set(this.describe(error));
        this._loaded.set(true);
        this._loading.set(false);
      },
    });
  }

  /**
   * The message for the screen. 400: the API's field messages. 503 (Kafka or Redis down): the API's own "detail" text.
   * 401 is handled by the auth interceptor (it logs out), so it needs no text here.
   */
  private describe(error: unknown): string {
    if (!(error instanceof HttpErrorResponse)) {
      return 'Something went wrong. Please try again.';
    }
    if (error.status === 0) {
      return 'Cannot reach the server. Please try again.';
    }

    const body = error.error;
    if (error.status === 400) {
      const messages = body?.errors ? Object.values(body.errors as Record<string, string[]>).flat() : [];
      return messages.length > 0 ? messages.join(' ') : 'Please check the fields.';
    }
    if (error.status === 403) {
      return 'You do not have permission to do this.';
    }
    if (typeof body?.detail === 'string') {
      return body.detail;
    }
    return 'Something went wrong. Please try again.';
  }
}
