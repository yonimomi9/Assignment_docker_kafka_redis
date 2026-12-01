import { Component, output } from '@angular/core';

/** The panel on the right. Empty for now: messages arrive in Stage 7. */
@Component({
  selector: 'app-message-board',
  templateUrl: './message-board.html',
  styleUrl: './message-board.css',
})
export class MessageBoard {
  readonly closed = output<void>();
}
