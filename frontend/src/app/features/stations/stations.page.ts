import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { PageHeader } from '../../shared/ui/page-header/page-header';
import { STATION_COLUMNS, StationSortBy, StationStatus } from './station.model';
import { StationColumnsStore } from './station-columns.store';
import { ColumnPicker } from './column-picker/column-picker';
import { RefreshControl } from './refresh-control/refresh-control';
import { ReleaseBar } from './release-bar/release-bar';
import { StationsTable } from './stations-table/stations-table';
import { StationsStore } from './stations.store';
import { TabItem, Tabs } from './tabs/tabs';

@Component({
  selector: 'app-stations-page',
  imports: [ReactiveFormsModule, PageHeader, Tabs, StationsTable, ReleaseBar, RefreshControl, ColumnPicker],
  templateUrl: './stations.page.html',
  styleUrl: './stations.page.css',
  providers: [StationsStore, StationColumnsStore],
})
export class StationsPage {
  protected readonly store = inject(StationsStore);
  protected readonly columns = inject(StationColumnsStore);
  protected readonly allColumns = STATION_COLUMNS;
  protected readonly status: StationStatus = inject(ActivatedRoute).snapshot.data['status'];

  protected readonly tabs: TabItem[] = [
    { label: 'Blocked Endpoints', link: '/stations/blocked' },
    { label: 'Temporary released Endpoints', link: '/stations/released' },
  ];

  /** Same limit as the API (100 characters). */
  protected readonly maxSearchLength = 100;
  protected readonly search = new FormControl('', { nonNullable: true });

  protected toggleColumn(key: StationSortBy): void {
    this.columns.toggle(key);
    this.store.resetSortIfHidden(this.columns.visible());
  }

  protected resetColumns(): void {
    this.columns.reset();
  }

  constructor() {
    this.store.load(this.status);

    // Wait 300 ms after the last key, and only call the API when the text really changed.
    this.search.valueChanges
      .pipe(
        map((text) => text.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((text) => this.store.load(this.status, text));
  }
}
