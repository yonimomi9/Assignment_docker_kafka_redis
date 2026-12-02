import { Component, computed, input, output } from '@angular/core';
import { STATION_COLUMNS, SortDirection, Station, StationColumn, StationSortBy } from '../station.model';

/** Display only. The list and the ticked rows come from the page (the store), and clicks go back as events. */
@Component({
  selector: 'app-stations-table',
  templateUrl: './stations-table.html',
  styleUrl: './stations-table.css',
})
export class StationsTable {
  readonly stations = input.required<Station[]>();
  readonly showReleaseTime = input(false);
  /** Ids of the ticked rows. The store owns them. */
  readonly selectedIds = input<ReadonlySet<number>>(new Set());
  /** A row checkbox was clicked. */
  readonly rowToggled = output<number>();
  /** The header checkbox was clicked. */
  readonly allToggled = output<void>();
  /** The sorted column and direction, shown in the header. The page owns them. */
  readonly sortBy = input<StationSortBy>('mac');
  readonly sortDir = input<SortDirection>('asc');
  /** Emits the column whose header was clicked. The page decides what to do with it. */
  readonly sortChange = output<StationSortBy>();

  /** The columns to show (Mac ... Block type), in table order. The page decides which ones. */
  readonly columns = input<readonly StationColumn[]>(STATION_COLUMNS);

  /** How many data columns are drawn (shown columns, plus Release time). The CSS uses it for the smallest table width. */
  protected readonly dataColumnCount = computed(() => this.columns().length + (this.showReleaseTime() ? 1 : 0));

  /** Row checkbox + chevron + the shown columns + (Release time) + "..." : used for the empty-list row. */
  protected readonly columnCount = computed(() => this.columns().length + 3 + (this.showReleaseTime() ? 1 : 0));

  protected readonly allSelected = computed(
    () => this.stations().length > 0 && this.stations().every((s) => this.selectedIds().has(s.id)),
  );
  /** The header checkbox shows a dash when some, but not all, shown rows are ticked. */
  protected readonly someSelected = computed(
    () => !this.allSelected() && this.stations().some((s) => this.selectedIds().has(s.id)),
  );

  protected ariaSort(column: StationSortBy): 'ascending' | 'descending' | 'none' {
    if (column !== this.sortBy()) {
      return 'none';
    }
    return this.sortDir() === 'asc' ? 'ascending' : 'descending';
  }

  protected isSelected(id: number): boolean {
    return this.selectedIds().has(id);
  }

  /** Time left as HH:MM:SS, calculated when the table is drawn. The ticking countdown comes in Stage 4. */
  protected remaining(releasedUntil: string | null): string {
    if (!releasedUntil) {
      return '-';
    }
    const seconds = Math.max(0, Math.floor((new Date(releasedUntil).getTime() - Date.now()) / 1000));
    const part = (n: number) => String(n).padStart(2, '0');
    return `${part(Math.floor(seconds / 3600))}:${part(Math.floor((seconds % 3600) / 60))}:${part(seconds % 60)}`;
  }
}
