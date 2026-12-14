import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageHeader } from '../../shared/ui/page-header/page-header';
import { SeverityBadge } from '../../shared/ui/severity-badge/severity-badge';
import { HomeStore } from './home.store';

/** The landing page: station counts for everyone, the user count and the latest notifications for an Admin. */
@Component({
  selector: 'app-home-page',
  imports: [DatePipe, RouterLink, PageHeader, SeverityBadge],
  providers: [HomeStore],
  templateUrl: './home.page.html',
  styleUrl: './home.page.css',
})
export class HomePage {
  protected readonly store = inject(HomeStore);

  constructor() {
    this.store.load();
  }
}
