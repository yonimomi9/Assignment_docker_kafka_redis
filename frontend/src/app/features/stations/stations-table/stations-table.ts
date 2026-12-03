import { Component, computed, effect, inject, input, output } from '@angular/core';
import { SecondClock } from '../../../shared/clock/second-clock';
import { CountdownPipe } from '../../../shared/pipes/countdown.pipe';
import { SortButton } from '../../../shared/ui/sort-button/sort-button';
import { STATION_COLUMNS, SortDirection, Station, StationColumn, StationSortBy } from '../station.model';

/** Display only. The list and the ticked rows come from the page (the store), and clicks go back as events. */
@Component({
  selector: 'app-stations-table',
  templateUrl: './stations-table.html',
  styleUrl: './stations-table.css',
  imports: [CountdownPipe, SortButton],
  // One clock for this table, created with it and destroyed with it.
  providers: [SecondClock],
})
export class StationsTable {
  readonly stations = input.required<Station[]>();
  readonly showReleaseTime = input(false);

  /** The one-second clock behind the countdown pills. It runs only while the Release time column is shown. */
  protected readonly clock = inject(SecondClock);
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


  constructor() {
    // The Blocked tab has no countdown, so it never starts the timer.
    effect(() => {
      if (this.showReleaseTime()) {
        this.clock.start();
      } else {
        this.clock.stop();
      }
    });
  }
}
