import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { PageHeader } from '../../shared/ui/page-header/page-header';

/** Placeholder for the pages that have no design. The title comes from the route. */
@Component({
  selector: 'app-stub-page',
  imports: [PageHeader],
  templateUrl: './stub.page.html',
  styleUrl: './stub.page.css',
})
export class StubPage {
  protected readonly title: string = inject(ActivatedRoute).snapshot.data['title'] ?? '';
}
