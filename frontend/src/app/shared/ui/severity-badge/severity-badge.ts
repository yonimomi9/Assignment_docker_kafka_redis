import { Component, input } from '@angular/core';

/** The severity word of a notification in a small colored label. */
@Component({
  selector: 'app-severity-badge',
  templateUrl: './severity-badge.html',
  styleUrl: './severity-badge.css',
  host: { '[class]': 'severity().toLowerCase()' },
})
export class SeverityBadge {
  /** 'Info', 'Warning' or 'Critical', as the API sends it. */
  readonly severity = input.required<string>();
}
