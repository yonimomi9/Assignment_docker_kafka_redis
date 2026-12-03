import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { UserPageSize, UserRow, UserSortBy, UserSortDirection } from './user.model';
import { UsersService } from './users.service';

/** State of the Users screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class UsersStore {
  private readonly service = inject(UsersService);

  private readonly _items = signal<UserRow[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _page = signal(1);
  private readonly _pageSize = signal<UserPageSize>(50);
  private readonly _search = signal('');
  private readonly _sortBy = signal<UserSortBy>('username');
  private readonly _sortDir = signal<UserSortDirection>('asc');
  private readonly _loading = signal(false);
  private readonly _loaded = signal(false);
  private readonly _error = signal<string | null>(null);

  /** The call in progress. A newer load cancels it, so a slow old answer can never overwrite a newer one. */
  private current?: Subscription;

  readonly items = this._items.asReadonly();
  readonly totalCount = this._totalCount.asReadonly();
  readonly page = this._page.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly search = this._search.asReadonly();
  readonly sortBy = this._sortBy.asReadonly();
  readonly sortDir = this._sortDir.asReadonly();
  readonly loading = this._loading.asReadonly();
  /** True once the first answer (or error) has arrived. */
  readonly loaded = this._loaded.asReadonly();
  readonly error = this._error.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.current?.unsubscribe());
  }

  /** Loads the current page with the current search, sort and page size. */
  load(): void {
    this.current?.unsubscribe();
    this._loading.set(true);
    this._error.set(null);

    this.current = this.service
      .getUsers({
        search: this._search(),
        sortBy: this._sortBy(),
        sortDir: this._sortDir(),
        page: this._page(),
        pageSize: this._pageSize(),
      })
      .subscribe({
        next: (result) => {
          this._items.set(result.items);
          this._totalCount.set(result.totalCount);
          this._loaded.set(true);
          this._loading.set(false);
        },
        error: () => {
          this._items.set([]);
          this._totalCount.set(0);
          this._error.set('Could not load users.');
          this._loaded.set(true);
          this._loading.set(false);
        },
      });
  }

  /** Same column again flips the direction; a new column starts ascending. Then the list is loaded again. */
  setSort(column: UserSortBy): void {
    if (column === this._sortBy()) {
      this._sortDir.set(this._sortDir() === 'asc' ? 'desc' : 'asc');
    } else {
      this._sortBy.set(column);
      this._sortDir.set('asc');
    }
    this.load();
  }

  /** A new search can have fewer pages, so it starts again at page 1. */
  setSearch(text: string): void {
    this._search.set(text.trim());
    this._page.set(1);
    this.load();
  }
}
