import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { NotificationInput } from './notification.model';
import { NotificationsService } from './notifications.service';

/** State of the Notifications screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class NotificationsStore {
  private readonly service = inject(NotificationsService);

  private readonly _sending = signal(false);
  private readonly _success = signal<string | null>(null);
  private readonly _error = signal<string | null>(null);

  /** True while the request runs (the button is disabled). */
  readonly sending = this._sending.asReadonly();
  readonly success = this._success.asReadonly();
  readonly error = this._error.asReadonly();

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

  /**
   * The message for the screen. 400: the API's field messages. 503 (Kafka down): the API's own "detail" text.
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
      return 'You do not have permission to send notifications.';
    }
    if (typeof body?.detail === 'string') {
      return body.detail;
    }
    return 'Something went wrong. Please try again.';
  }
}
