import { Injectable, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { Station, StationStatus } from './station.model';
import { StationsService } from './stations.service';

/** State of the stations screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class StationsStore {
  private readonly service = inject(StationsService);

  private readonly _stations = signal<Station[]>([]);
  private readonly _loading = signal(false);
  private readonly _error = signal<string | null>(null);

  /** The call in progress. A newer load cancels it, so a slow old answer can never overwrite a newer one. */
  private current?: Subscription;

  readonly stations = this._stations.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();

  load(status: StationStatus, search = ''): void {
    this.current?.unsubscribe();
    this._loading.set(true);
    this._error.set(null);

    this.current = this.service.getStations(status, search).subscribe({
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
