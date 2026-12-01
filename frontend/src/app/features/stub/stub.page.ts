import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { PageHeader } from '../../shared/ui/page-header/page-header';

/** Temporary: stands in for pages that are built in later stages. Stage 8 replaces it with basic designed pages. */
@Component({
  selector: 'app-stub-page',
  imports: [PageHeader],
  templateUrl: './stub.page.html',
  styleUrl: './stub.page.css',
})
export class StubPage {
  protected readonly title: string = inject(ActivatedRoute).snapshot.data['title'] ?? '';
}
