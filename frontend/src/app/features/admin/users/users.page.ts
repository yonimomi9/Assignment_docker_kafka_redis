import { Component, DestroyRef, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { SortButton } from '../../../shared/ui/sort-button/sort-button';
import { USER_PAGE_SIZES, UserPageSize } from './user.model';
import { UsersStore } from './users.store';

/** Admin settings > Users (04-admin-users.png). Lives inside the admin layout. */
@Component({
  selector: 'app-users-page',
  imports: [ReactiveFormsModule, SortButton],
  templateUrl: './users.page.html',
  styleUrl: './users.page.css',
  providers: [UsersStore],
})
export class UsersPage {
  protected readonly store = inject(UsersStore);

  /** Same limit as the API (100 characters). */
  protected readonly maxSearchLength = 100;
  protected readonly search = new FormControl('', { nonNullable: true });

  protected readonly pageSizes = USER_PAGE_SIZES;

  /** "11-20 of 23": the rows shown on this page. */
  protected readonly range = computed(() => {
    const first = (this.store.page() - 1) * this.store.pageSize() + 1;
    const last = first + this.store.items().length - 1;
    return `${first}-${last} of ${this.store.totalCount()}`;
  });

  /** Paging controls only when there is more than one page. */
  protected readonly showPager = computed(() => this.store.totalCount() > this.store.pageSize());

  protected choosePageSize(event: Event): void {
    this.store.setPageSize(Number((event.target as HTMLSelectElement).value) as UserPageSize);
  }

  protected readonly usernameSort = computed<'ascending' | 'descending' | 'none'>(() =>
    this.store.sortBy() === 'username' ? (this.store.sortDir() === 'asc' ? 'ascending' : 'descending') : 'none',
  );

  constructor() {
    this.store.load();

    // Wait 300 ms after the last key, and only call the API when the text really changed (same as Stations).
    this.search.valueChanges
      .pipe(
        map((text) => text.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((text) => this.store.setSearch(text));
  }
}
