import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { ReleaseHours, ReleaseResult, SortDirection, Station, StationSortBy, StationStatus } from './station.model';
import { StationsService } from './stations.service';

/** How long the "2 released, 1 skipped" message stays on screen. */
const RESULT_MESSAGE_MS = 4000;

/** State of the stations screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class StationsStore {
  private readonly service = inject(StationsService);

  private readonly _stations = signal<Station[]>([]);
  private readonly _loading = signal(false);
  private readonly _error = signal<string | null>(null);
  private readonly _sortBy = signal<StationSortBy>('mac');
  private readonly _sortDir = signal<SortDirection>('asc');
  private readonly _selectedIds = signal<ReadonlySet<number>>(new Set());
  private readonly _releasing = signal(false);
  private readonly _releaseError = signal<string | null>(null);
  private readonly _releaseMessage = signal<string | null>(null);

  /** What the last load asked for, so a sort change can load again with the same status and search. */
  private status?: StationStatus;
  private search = '';

  /** The call in progress. A newer load cancels it, so a slow old answer can never overwrite a newer one. */
  private current?: Subscription;
  private messageTimer?: ReturnType<typeof setTimeout>;

  readonly stations = this._stations.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly sortBy = this._sortBy.asReadonly();
  readonly sortDir = this._sortDir.asReadonly();
  readonly selectedIds = this._selectedIds.asReadonly();
  readonly selectedCount = computed(() => this._selectedIds().size);
  readonly releasing = this._releasing.asReadonly();
  readonly releaseError = this._releaseError.asReadonly();
  /** A short result such as "2 released, 1 skipped". It clears itself after a few seconds. */
  readonly releaseMessage = this._releaseMessage.asReadonly();

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.messageTimer));
  }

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

  toggle(id: number): void {
    const next = new Set(this._selectedIds());
    if (!next.delete(id)) {
      next.add(id);
    }
    this._selectedIds.set(next);
  }

  /** Ticks every row that is loaded now. If they are all ticked already, clears the selection. */
  toggleAll(): void {
    const shown = this._stations().map((s) => s.id);
    const allTicked = shown.length > 0 && shown.every((id) => this._selectedIds().has(id));
    this._selectedIds.set(allTicked ? new Set() : new Set(shown));
  }

  clearSelection(): void {
    this._selectedIds.set(new Set());
  }

  /** Releases the ticked stations, then loads the list again (which also clears the selection). */
  release(hours: ReleaseHours): void {
    if (this._releasing() || this._selectedIds().size === 0) {
      return;
    }

    this._releasing.set(true);
    this._releaseError.set(null);

    this.service.releaseStations([...this._selectedIds()], hours).subscribe({
      next: (result) => {
        this._releasing.set(false);
        this.showMessage(result);
        this.fetch();
      },
      error: () => {
        // The selection stays, so the user can try again.
        this._releasing.set(false);
        this._releaseError.set('Could not release the stations. Please try again.');
      },
    });
  }

  private showMessage(result: ReleaseResult): void {
    const skipped = result.skippedIds.length;
    this._releaseMessage.set(`${result.releasedCount} released${skipped > 0 ? `, ${skipped} skipped` : ''}`);

    clearTimeout(this.messageTimer);
    this.messageTimer = setTimeout(() => this._releaseMessage.set(null), RESULT_MESSAGE_MS);
  }

  private fetch(): void {
    this.current?.unsubscribe();
    // A new list is coming, so a ticked row could disappear. Start with nothing ticked.
    this.clearSelection();
    this._loading.set(true);
    this._error.set(null);

    this.current = this.service.getStations(this.status, this.search, this._sortBy(), this._sortDir()).subscribe({
      next: (stations) => {
        this._stations.set(stations);
        // Rows ticked while the list was loading stay only if they are still shown.
        const shown = new Set(stations.map((s) => s.id));
        this._selectedIds.set(new Set([...this._selectedIds()].filter((id) => shown.has(id))));
        this._loading.set(false);
      },
      error: () => {
        this._stations.set([]);
        this._selectedIds.set(new Set());
        this._error.set('Could not load stations.');
        this._loading.set(false);
      },
    });
  }
}
