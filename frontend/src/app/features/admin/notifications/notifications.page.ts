import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  NOTIFICATION_BODY_MAX,
  NOTIFICATION_SEVERITIES,
  NOTIFICATION_TITLE_MAX,
  NotificationSeverity,
} from './notification.model';
import { NotificationsStore } from './notifications.store';
import { SeverityBadge } from '../../../shared/ui/severity-badge/severity-badge';

/** Not only spaces. (Validators.required accepts "   ", the API does not.) */
const NOT_BLANK = /\S/;

/**
 * Admin settings > Notifications: the form that sends a notification to Kafka, and the table of the stored ones.
 * There is no design for this screen (Rule 10 exception), so the styling is minimal.
 */
@Component({
  selector: 'app-notifications-page',
  imports: [ReactiveFormsModule, DatePipe, SeverityBadge],
  templateUrl: './notifications.page.html',
  styleUrl: './notifications.page.css',
  providers: [NotificationsStore],
})
export class NotificationsPage {
  protected readonly store = inject(NotificationsStore);
  protected readonly severities = NOTIFICATION_SEVERITIES;

  protected readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(NOTIFICATION_TITLE_MAX)],
    }),
    body: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(NOTIFICATION_BODY_MAX)],
    }),
    // The exact words the API expects (it is case-sensitive).
    severity: new FormControl<NotificationSeverity>('Info', { nonNullable: true, validators: [Validators.required] }),
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched(); // shows the messages under the empty fields
      return;
    }
    const v = this.form.getRawValue();
    this.store.send({ title: v.title.trim(), body: v.body.trim(), severity: v.severity }, () =>
      this.form.reset({ title: '', body: '', severity: 'Info' }),
    );
  }

  /** The first problem of a field, in plain words, or null. Shown only after the field was touched. */
  protected errorOf(field: 'title' | 'body', label: string): string | null {
    const control = this.form.controls[field];
    if (!control.touched || !control.errors) {
      return null;
    }
    if (control.errors['required'] || control.errors['pattern']) return `${label} is required.`;
    if (control.errors['maxlength']) return `${label} can have at most ${control.errors['maxlength'].requiredLength} characters.`;
    return null;
  }
}
