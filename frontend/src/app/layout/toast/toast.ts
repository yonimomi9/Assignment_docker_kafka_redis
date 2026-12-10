import { Component, inject } from '@angular/core';
import { ToastStore } from '../../core/notifications/toast.store';

/** The live notification popups, fixed in a corner. Mounted once in the shell, so every page shows them. */
@Component({
  selector: 'app-toasts',
  templateUrl: './toast.html',
  styleUrl: './toast.css',
})
export class Toasts {
  private readonly store = inject(ToastStore);

  protected readonly toasts = this.store.toasts;

  protected close(id: string): void {
    this.store.dismiss(id);
  }
}
