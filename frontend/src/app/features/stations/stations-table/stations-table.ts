import { Component, computed, input, signal } from '@angular/core';
import { Station } from '../station.model';

/** Display only: gets the list from the page. Ticked rows are kept here for now. */
@Component({
  selector: 'app-stations-table',
  templateUrl: './stations-table.html',
  styleUrl: './stations-table.css',
})
export class StationsTable {
  readonly stations = input.required<Station[]>();
  readonly showReleaseTime = input(false);

  private readonly selected = signal<ReadonlySet<number>>(new Set());

  protected readonly allSelected = computed(
    () => this.stations().length > 0 && this.stations().every((s) => this.selected().has(s.id)),
  );
  protected readonly someSelected = computed(() => this.selected().size > 0 && !this.allSelected());

  protected isSelected(id: number): boolean {
    return this.selected().has(id);
  }

  protected toggle(id: number): void {
    const next = new Set(this.selected());
    if (!next.delete(id)) {
      next.add(id);
    }
    this.selected.set(next);
  }

  protected toggleAll(): void {
    this.selected.set(this.allSelected() ? new Set() : new Set(this.stations().map((s) => s.id)));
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
