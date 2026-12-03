import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { UsersStore } from './users.store';

/** Admin settings > Users. For now (5d) a bare list to see real data; the table comes in 5e. */
@Component({
  selector: 'app-users-page',
  imports: [ReactiveFormsModule],
  templateUrl: './users.page.html',
  styleUrl: './users.page.css',
  providers: [UsersStore],
})
export class UsersPage {
  protected readonly store = inject(UsersStore);

  /** Same limit as the API (100 characters). */
  protected readonly maxSearchLength = 100;
  protected readonly search = new FormControl('', { nonNullable: true });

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
