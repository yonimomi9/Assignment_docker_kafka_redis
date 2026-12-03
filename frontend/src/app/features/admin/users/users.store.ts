import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, Subscription } from 'rxjs';
import { UserFieldErrors, UserInput, UserPageSize, UserRow, UserSortBy, UserSortDirection } from './user.model';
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
  private readonly _saving = signal(false);
  private readonly _saveError = signal<string | null>(null);
  private readonly _fieldErrors = signal<UserFieldErrors>({});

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
  /** True while a create, update or remove request is running. */
  readonly saving = this._saving.asReadonly();
  /** A message for the open dialog (409 text, or a short generic message). */
  readonly saveError = this._saveError.asReadonly();
  /** Field errors from a 400 answer, mapped to the form fields. */
  readonly fieldErrors = this._fieldErrors.asReadonly();
  /** Number of pages (at least 1, so "page 1 of 1" also works for an empty list). */
  readonly pageCount = computed(() => Math.max(1, Math.ceil(this._totalCount() / this._pageSize())));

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
          // The page can be past the end, for example after the last user of the last page was removed.
          // Then go back to the last page that has rows and load again.
          const lastPage = Math.max(1, Math.ceil(result.totalCount / this._pageSize()));
          if (result.items.length === 0 && this._page() > lastPage) {
            this._page.set(lastPage);
            this.load();
            return;
          }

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

  /** Clears old dialog errors. Call it when a dialog opens. */
  resetSaveState(): void {
    this._saveError.set(null);
    this._fieldErrors.set({});
  }

  /** Creates a user. On success the list reloads (same search, sort and page) and onDone runs (the dialog closes). */
  createUser(input: UserInput, onDone: () => void): void {
    this.save(this.service.createUser(input), onDone);
  }

  updateUser(id: number, input: UserInput, onDone: () => void): void {
    this.save(this.service.updateUser(id, input), onDone);
  }

  /** After a remove the page can be past the end; load() then goes back to the last page with rows. */
  removeUser(id: number, onDone: () => void): void {
    this.save(this.service.removeUser(id), onDone);
  }

  /** Shared by create, update and remove. On failure the dialog stays open and shows the error. */
  private save(request: Observable<unknown>, onDone: () => void): void {
    if (this._saving()) {
      return;
    }
    this._saving.set(true);
    this.resetSaveState();

    request.subscribe({
      next: () => {
        this._saving.set(false);
        onDone();
        this.load();
      },
      error: (error: unknown) => {
        this._saving.set(false);
        this.showSaveError(error);
      },
    });
  }

  /**
   * 400: the field errors (keyed Username, Email, ... by the server) go to the matching form fields.
   * 404 / 409: the server's message (for example "The username ... is already taken."). Anything else: a short message.
   */
  private showSaveError(error: unknown): void {
    const status = error instanceof HttpErrorResponse ? error.status : 0;
    const body = error instanceof HttpErrorResponse ? error.error : null;

    if (status === 400 && body?.errors) {
      const fields: UserFieldErrors = {};
      for (const [key, messages] of Object.entries(body.errors as Record<string, string[]>)) {
        const field = (key.charAt(0).toLowerCase() + key.slice(1)) as keyof UserInput;
        if (['username', 'firstName', 'lastName', 'email'].includes(field)) {
          fields[field] = messages[0];
        }
      }
      this._fieldErrors.set(fields);
      this._saveError.set(Object.keys(fields).length > 0 ? null : 'Please check the fields.');
      return;
    }

    if ((status === 404 || status === 409) && typeof body?.detail === 'string') {
      this._saveError.set(body.detail);
      return;
    }

    this._saveError.set('Something went wrong. Please try again.');
  }

  /** Goes to another page (kept between 1 and the last page). */
  setPage(page: number): void {
    const next = Math.min(Math.max(1, page), this.pageCount());
    if (next === this._page()) {
      return;
    }
    this._page.set(next);
    this.load();
  }

  /** A new page size changes the number of pages, so it starts again at page 1. */
  setPageSize(size: UserPageSize): void {
    if (size === this._pageSize()) {
      return;
    }
    this._pageSize.set(size);
    this._page.set(1);
    this.load();
  }

  /** A new search can have fewer pages, so it starts again at page 1. */
  setSearch(text: string): void {
    this._search.set(text.trim());
    this._page.set(1);
    this.load();
  }
}
