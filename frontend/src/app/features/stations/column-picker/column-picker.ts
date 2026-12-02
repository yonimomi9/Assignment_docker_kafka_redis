import { Component, ElementRef, HostListener, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { StationColumn, StationSortBy } from '../station.model';

/** "Customize Columns" button with a small panel of checkboxes. Display only: it reports clicks. */
@Component({
  selector: 'app-column-picker',
  templateUrl: './column-picker.html',
  styleUrl: './column-picker.css',
})
export class ColumnPicker {
  /** All columns that can be customized. */
  readonly columns = input.required<readonly StationColumn[]>();
  /** The keys that are shown now. */
  readonly visible = input.required<ReadonlySet<StationSortBy>>();

  readonly columnToggled = output<StationSortBy>();
  readonly resetClicked = output<void>();

  protected readonly open = signal(false);
  /** The last shown column cannot be hidden, so its checkbox is disabled. */
  protected readonly onlyOneLeft = computed(() => this.visible().size === 1);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');

  protected toggleOpen(): void {
    this.open.update((value) => !value);
  }

  /** Closes the panel. Focus goes back to the button, so keyboard users do not lose their place. */
  protected close(): void {
    this.open.set(false);
    this.trigger().nativeElement.focus();
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    if (this.open()) {
      this.close();
    }
  }

  /** A click anywhere outside the picker closes the panel (focus stays where the user clicked). */
  @HostListener('document:click', ['$event'])
  protected onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.open.set(false);
    }
  }

  /** Tabbing out of the panel closes it. */
  protected onFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (this.open() && next && !this.host.nativeElement.contains(next)) {
      this.open.set(false);
    }
  }
}
