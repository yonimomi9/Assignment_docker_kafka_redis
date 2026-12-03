import { DatePipe } from '@angular/common';
import { Component, inject, output, signal } from '@angular/core';
import { MessageBoardStore } from './message-board.store';
import { MessageType } from './message.model';

type BoardTab = 'messages' | 'advanced';

/** The panel on the right. Read-only: it shows the messages from the API once, when it opens. */
@Component({
  selector: 'app-message-board',
  imports: [DatePipe],
  providers: [MessageBoardStore],
  templateUrl: './message-board.html',
  styleUrl: './message-board.css',
})
export class MessageBoard {
  protected readonly store = inject(MessageBoardStore);
  protected readonly tab = signal<BoardTab>('messages');

  readonly closed = output<void>();

  /** Tile color class and icon class per message type. */
  protected readonly look: Record<MessageType, { tile: string; icon: string }> = {
    StationReleased: { tile: 'tile-green', icon: 'icon-message-station' },
    StationsBlocked: { tile: 'tile-orange', icon: 'icon-message-station' },
    User: { tile: 'tile-blue', icon: 'icon-message-user' },
    Segment: { tile: 'tile-purple', icon: 'icon-admin-segments' },
    Error: { tile: 'tile-red', icon: 'icon-message-error' },
    Success: { tile: 'tile-green', icon: 'icon-message-success' },
  };

  constructor() {
    // The board is created each time it opens (shell uses @if), so this runs on every open.
    this.store.load();
  }
}
