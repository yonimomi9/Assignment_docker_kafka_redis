import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { BoardMessage } from './message.model';
import { MessagesService } from './messages.service';

/** State of the message board. Provided by the board component, so it lives only while the board is shown. */
@Injectable()
export class MessageBoardStore {
  private readonly service = inject(MessagesService);

  private readonly _messages = signal<BoardMessage[]>([]);
  private readonly _loading = signal(false);
  private readonly _error = signal<string | null>(null);

  private current?: Subscription;

  readonly messages = this._messages.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.current?.unsubscribe());
  }

  /** Loads the messages once. Called when the board opens. */
  load(): void {
    this.current?.unsubscribe();
    this._loading.set(true);
    this._error.set(null);

    this.current = this.service.getMessages().subscribe({
      next: (messages) => {
        this._messages.set(messages);
        this._loading.set(false);
      },
      error: () => {
        this._messages.set([]);
        this._loading.set(false);
        this._error.set('Could not load messages.');
      },
    });
  }
}
