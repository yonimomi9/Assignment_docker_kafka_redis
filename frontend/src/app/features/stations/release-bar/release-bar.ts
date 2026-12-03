import { Component, computed, input, output } from '@angular/core';
import { ReleaseHours } from '../station.model';

/** "Release stations for [10 Hours] [1 hour]". Display only: it reports a click and the page does the work. */
@Component({
  selector: 'app-release-bar',
  templateUrl: './release-bar.html',
  styleUrl: './release-bar.css',
})
export class ReleaseBar {
  readonly selectedCount = input(0);
  /** True while the release request is running. */
  readonly busy = input(false);
  /** Short result such as "2 released, 1 skipped". */
  readonly message = input<string | null>(null);
  readonly error = input<string | null>(null);
  readonly release = output<ReleaseHours>();

  protected readonly disabled = computed(() => this.busy() || this.selectedCount() === 0);
}
