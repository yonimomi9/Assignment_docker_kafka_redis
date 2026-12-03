import { Component, ElementRef, effect, input, output, viewChild } from '@angular/core';

/** "Remove user" confirm (06-remove-user.png). A native <dialog>, like the Add / Edit dialog. */
@Component({
  selector: 'app-remove-user-dialog',
  templateUrl: './remove-user-dialog.html',
  styleUrl: './remove-user-dialog.css',
})
export class RemoveUserDialog {
  readonly open = input(false);
  readonly username = input('');
  readonly busy = input(false);
  readonly error = input<string | null>(null);
  readonly confirmed = output<void>();
  readonly closed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) {
        dialog.showModal();
      } else if (!this.open() && dialog.open) {
        dialog.close();
      }
    });
  }
}
