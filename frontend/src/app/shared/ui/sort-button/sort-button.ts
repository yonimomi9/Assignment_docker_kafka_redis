import { Component, input, output } from '@angular/core';

/**
 * The text of a sortable table header: a button that turns blue with a small caret when its column is the
 * sorted one. Used by the Stations and the Users tables. The table puts aria-sort on its own <th>.
 */
@Component({
  selector: 'app-sort-button',
  templateUrl: './sort-button.html',
  styleUrl: './sort-button.css',
})
export class SortButton {
  readonly label = input.required<string>();
  /** True when this column is the sorted one. */
  readonly active = input(false);
  readonly direction = input<'asc' | 'desc'>('asc');
  readonly pressed = output<void>();
}
