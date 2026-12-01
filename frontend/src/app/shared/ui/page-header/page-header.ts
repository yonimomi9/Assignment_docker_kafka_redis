import { Component, input } from '@angular/core';

/** Page title with the home icon and a breadcrumb label next to it. */
@Component({
  selector: 'app-page-header',
  templateUrl: './page-header.html',
  styleUrl: './page-header.css',
})
export class PageHeader {
  readonly title = input.required<string>();
}
