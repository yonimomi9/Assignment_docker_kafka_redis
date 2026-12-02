import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { StationStatus } from './station.model';
import { StationsStore } from './stations.store';

/** Temporary raw list. Part 3e replaces it with the real table. */
@Component({
  selector: 'app-stations-page',
  templateUrl: './stations.page.html',
  styleUrl: './stations.page.css',
  providers: [StationsStore],
})
export class StationsPage {
  protected readonly store = inject(StationsStore);
  protected readonly status: StationStatus = inject(ActivatedRoute).snapshot.data['status'];

  constructor() {
    this.store.load(this.status);
  }
}
