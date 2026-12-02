import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import {
  RefreshSeconds,
  ReleaseHours,
  ReleaseResult,
  SortDirection,
  Station,
  StationSortBy,
  StationStatus,
} from './station.model';
import { StationsService } from './stations.service';

/** How long the "2 released, 1 skipped" message stays on screen. */
const RESULT_MESSAGE_MS = 4000;

/**
 * 'replace': first load, search, sort. The list may change completely, so the selection is cleared
 *   and a failure shows the blocking error.
 * 'refresh': refresh button, timer, reload after a release. The old rows stay on screen, ticked rows
 *   that still exist stay ticked, and a failure only shows a small message.
 */
type LoadMode = 'replace' | 'refresh';

/** State of the stations screen. Provided by the page, so it starts fresh on every visit. */
@Injectable()
export class StationsStore {
  private readonly service = inject(StationsService);

  private readonly _stations = signal<Station[]>([]);
  private readonly _loading = signal(false);
  private readonly _loaded = signal(false);
  private readonly _error = signal<string | null>(null);
  private readonly _refreshError = signal<string | null>(null);
  private readonly _refreshSeconds = signal<RefreshSeconds>(10);
  private readonly _sortBy = signal<StationSortBy>('mac');
  private readonly _sortDir = signal<SortDirection>('asc');
  private readonly _selectedIds = signal<ReadonlySet<number>>(new Set());
  private readonly _releasing = signal(false);
  private readonly _releaseError = signal<string | null>(null);
  private readonly _releaseMessage = signal<string | null>(null);

  /** What the last load asked for, so a refresh or a sort change can ask again with the same status and search. */
  private status?: StationStatus;
  private search = '';

  /** The call in progress. A newer load cancels it, so a slow old answer can never overwrite a newer one. */
  private current?: Subscription;
  private messageTimer?: ReturnType<typeof setTimeout>;
  private refreshTimer?: ReturnType<typeof setInterval>;

  readonly stations = this._stations.asReadonly();
  /** True while any list request is running. */
  readonly loading = this._loading.asReadonly();
  /** True once the first answer (or error) has arrived. Before that the page shows "Loading…". */
  readonly loaded = this._loaded.asReadonly();
  /** Blocking error: the list could not be loaded at all. */
  readonly error = this._error.asReadonly();
  /** Small error: a refresh failed, the old rows are still shown. */
  readonly refreshError = this._refreshError.asReadonly();
  readonly refreshSeconds = this._refreshSeconds.asReadonly();
  readonly sortBy = this._sortBy.asReadonly();
  readonly sortDir = this._sortDir.asReadonly();
  readonly selectedIds = this._selectedIds.asReadonly();
  readonly selectedCount = computed(() => this._selectedIds().size);
  readonly releasing = this._releasing.asReadonly();
  readonly releaseError = this._releaseError.asReadonly();
  /** A short result such as "2 released, 1 skipped". It clears itself after a few seconds. */
  readonly releaseMessage = this._releaseMessage.asReadonly();

  constructor() {
    // The store lives as long as the page. When the page is destroyed, nothing may keep running.
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.messageTimer);
      clearInterval(this.refreshTimer);
      this.current?.unsubscribe();
    });
  }

  load(status: StationStatus, search = ''): void {
    this.status = status;
    this.search = search;
    this.fetch('replace');
  }

  /**
   * Loads the list again with the same status, search and sort, without clearing the screen.
   * Used by the Refresh button and by the timer. It does nothing while another request is running,
   * so two requests never overlap.
   */
  refresh(): void {
    if (!this.status || this._loading() || this._releasing()) {
      return;
    }
    this.fetch('refresh');
  }

  /** Sets the auto-refresh period. 0 turns it off. The period starts again from zero. */
  setRefreshSeconds(seconds: RefreshSeconds): void {
    this._refreshSeconds.set(seconds);
    this.restartTimer();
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
      this.fetch('replace');
    }
  }

  /**
   * Call this after columns were hidden. If the sorted column is no longer shown, the sort goes back to the
   * default (Mac ascending). The list is loaded again only when that changes the order, because sorting is done
   * by the server. Hiding any other column causes no request.
   */
  resetSortIfHidden(visible: ReadonlySet<StationSortBy>): void {
    if (visible.has(this._sortBy())) {
      return;
    }

    const isDefault = this._sortBy() === 'mac' && this._sortDir() === 'asc';
    if (isDefault) {
      return; // already the default order, nothing changes
    }

    this._sortBy.set('mac');
    this._sortDir.set('asc');
    if (this.status) {
      this.fetch('replace');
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

  /** Releases the ticked stations, clears the selection and loads the list again. */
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
        this.clearSelection();
        this.fetch('refresh');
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

  /** Every load starts the auto-refresh period again, so the next automatic refresh is a full period away. */
  private restartTimer(): void {
    clearInterval(this.refreshTimer);
    this.refreshTimer = undefined;

    const seconds = this._refreshSeconds();
    if (seconds > 0 && this.status) {
      this.refreshTimer = setInterval(() => this.refresh(), seconds * 1000);
    }
  }

  private fetch(mode: LoadMode): void {
    this.current?.unsubscribe();
    if (mode === 'replace') {
      // A different list is coming, so a ticked row could disappear. Start with nothing ticked.
      this.clearSelection();
      this._error.set(null);
      this._refreshError.set(null);
    }
    this._loading.set(true);
    this.restartTimer();

    this.current = this.service.getStations(this.status, this.search, this._sortBy(), this._sortDir()).subscribe({
      next: (stations) => {
        this._stations.set(stations);
        // Keep ticked rows that are still in the list (also rows ticked while the list was loading).
        const shown = new Set(stations.map((s) => s.id));
        this._selectedIds.set(new Set([...this._selectedIds()].filter((id) => shown.has(id))));
        this._error.set(null);
        this._refreshError.set(null);
        this._loaded.set(true);
        this._loading.set(false);
      },
      error: () => {
        this._loaded.set(true);
        this._loading.set(false);
        if (mode === 'replace') {
          this._stations.set([]);
          this._selectedIds.set(new Set());
          this._error.set('Could not load stations.');
        } else if (!this._error()) {
          // Keep the old rows. The timer (if on) tries again at the next tick.
          this._refreshError.set(
            this._refreshSeconds() > 0
              ? 'Could not refresh the list. Trying again soon.'
              : 'Could not refresh the list.',
          );
        }
      },
    });
  }
}
