import { Injectable, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { SortDirection, Station, StationSortBy, StationStatus } from './station.model';
import { StationsService } from './stations.service';

/** State of the stations screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class StationsStore {
  private readonly service = inject(StationsService);

  private readonly _stations = signal<Station[]>([]);
  private readonly _loading = signal(false);
  private readonly _error = signal<string | null>(null);
  private readonly _sortBy = signal<StationSortBy>('mac');
  private readonly _sortDir = signal<SortDirection>('asc');

  /** What the last load asked for, so a sort change can load again with the same status and search. */
  private status?: StationStatus;
  private search = '';

  /** The call in progress. A newer load cancels it, so a slow old answer can never overwrite a newer one. */
  private current?: Subscription;

  readonly stations = this._stations.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly sortBy = this._sortBy.asReadonly();
  readonly sortDir = this._sortDir.asReadonly();

  load(status: StationStatus, search = ''): void {
    this.status = status;
    this.search = search;
    this.fetch();
  }

  /** Same column again flips the direction. A new column starts ascending. Then the list is loaded from the server. */
  sort(column: StationSortBy): void {
    if (column === this._sortBy()) {
      this._sortDir.set(this._sortDir() === 'asc' ? 'desc' : 'asc');
    } else {
      this._sortBy.set(column);
      this._sortDir.set('asc');
    }

    if (this.status) {
      this.fetch();
    }
  }

  private fetch(): void {
    this.current?.unsubscribe();
    this._loading.set(true);
    this._error.set(null);

    this.current = this.service.getStations(this.status, this.search, this._sortBy(), this._sortDir()).subscribe({
      next: (stations) => {
        this._stations.set(stations);
        this._loading.set(false);
      },
      error: () => {
        this._stations.set([]);
        this._error.set('Could not load stations.');
        this._loading.set(false);
      },
    });
  }
}
