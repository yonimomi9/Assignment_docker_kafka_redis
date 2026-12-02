import { Component, input, output } from '@angular/core';
import { RefreshSeconds } from '../station.model';

interface IntervalOption {
  value: RefreshSeconds;
  label: string;
}

/** "Refresh: Every 10 s" selector and the Refresh button. Display only: it reports what the user chose. */
@Component({
  selector: 'app-refresh-control',
  templateUrl: './refresh-control.html',
  styleUrl: './refresh-control.css',
})
export class RefreshControl {
  readonly seconds = input<RefreshSeconds>(10);
  /** True while the list is loading. The Refresh button then shows a small spinner. */
  readonly busy = input(false);
  /** A small message when a refresh failed. It does not hide anything. */
  readonly error = input<string | null>(null);

  readonly refresh = output<void>();
  readonly secondsChange = output<RefreshSeconds>();

  protected readonly options: IntervalOption[] = [
    { value: 0, label: 'Off' },
    { value: 10, label: 'Every 10 s' },
    { value: 30, label: 'Every 30 s' },
    { value: 60, label: 'Every 1 min' },
  ];

  protected choose(event: Event): void {
    this.secondsChange.emit(Number((event.target as HTMLSelectElement).value) as RefreshSeconds);
  }
}
