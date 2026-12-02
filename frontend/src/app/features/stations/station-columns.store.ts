import { Injectable, computed, signal } from '@angular/core';
import { STATION_COLUMNS, StationColumn, StationSortBy } from './station.model';

/** The one localStorage key for this setting. */
export const COLUMNS_STORAGE_KEY = 'dashop.stations.columns';

/**
 * Which table columns are shown. A view setting only: no request to the server.
 * Provided by the page; the choice is kept in localStorage, so both tabs and a page refresh see the same columns.
 */
@Injectable()
export class StationColumnsStore {
  private readonly _visible = signal<ReadonlySet<StationSortBy>>(loadSaved());

  readonly visible = this._visible.asReadonly();
  /** The shown columns, always in table order. */
  readonly columns = computed<StationColumn[]>(() => STATION_COLUMNS.filter((c) => this._visible().has(c.key)));

  isVisible(key: StationSortBy): boolean {
    return this._visible().has(key);
  }

  /** Shows or hides one column. The last shown column cannot be hidden. */
  toggle(key: StationSortBy): void {
    const next = new Set(this._visible());
    if (next.has(key)) {
      if (next.size === 1) {
        return;
      }
      next.delete(key);
    } else {
      next.add(key);
    }
    this.set(next);
  }

  reset(): void {
    this.set(allKeys());
  }

  private set(visible: Set<StationSortBy>): void {
    this._visible.set(visible);
    save(visible);
  }
}

function allKeys(): Set<StationSortBy> {
  return new Set(STATION_COLUMNS.map((c) => c.key));
}

/**
 * Reads the saved choice. Anything that is not an array of known column names (and at least one) is ignored
 * and all columns are shown. Reading can fail (blocked storage, broken JSON), so it never throws.
 */
function loadSaved(): Set<StationSortBy> {
  try {
    const raw = localStorage.getItem(COLUMNS_STORAGE_KEY);
    if (raw === null) {
      return allKeys();
    }

    const saved: unknown = JSON.parse(raw);
    const known = new Set<string>(STATION_COLUMNS.map((c) => c.key));
    if (Array.isArray(saved) && saved.length > 0 && saved.every((k) => typeof k === 'string' && known.has(k))) {
      return new Set(saved as StationSortBy[]);
    }
  } catch {
    // ignore: fall back to all columns
  }
  return allKeys();
}

/** Saves the shown columns in table order. A full or blocked storage is ignored: the setting then lasts until reload. */
function save(visible: ReadonlySet<StationSortBy>): void {
  try {
    const keys = STATION_COLUMNS.filter((c) => visible.has(c.key)).map((c) => c.key);
    localStorage.setItem(COLUMNS_STORAGE_KEY, JSON.stringify(keys));
  } catch {
    // ignore
  }
}
