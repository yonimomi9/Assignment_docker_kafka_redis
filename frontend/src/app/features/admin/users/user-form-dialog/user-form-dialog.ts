import { Component, ElementRef, effect, input, output, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { UserFieldErrors, UserInput, UserRow } from '../user.model';

/** Same rule as the server: 3 to 30 letters, digits, dot, dash or underscore. */
const USERNAME_PATTERN = /^\s*[A-Za-z0-9._-]+\s*$/;

/**
 * "Add user" / "Edit user" (05-edit-user.png). A native <dialog> opened with showModal(): the browser keeps the
 * focus inside it, Escape closes it, and the focus goes back to the button that opened it.
 */
@Component({
  selector: 'app-user-form-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './user-form-dialog.html',
  styleUrl: './user-form-dialog.css',
})
export class UserFormDialog {
  readonly open = input(false);
  /** The user to edit, or null to add a new one. */
  readonly user = input<UserRow | null>(null);
  readonly saving = input(false);
  readonly error = input<string | null>(null);
  readonly fieldErrors = input<UserFieldErrors>({});
  readonly save = output<UserInput>();
  readonly closed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  protected readonly form = new FormGroup({
    username: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(3), Validators.maxLength(30), Validators.pattern(USERNAME_PATTERN)],
    }),
    firstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    lastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(100)],
    }),
  });

  constructor() {
    // Open or close the native dialog when the page says so. Opening fills the form (empty for Add).
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) {
        const user = this.user();
        this.form.reset({
          username: user?.username ?? '',
          firstName: user?.firstName ?? '',
          lastName: user?.lastName ?? '',
          email: user?.email ?? '',
        });
        dialog.showModal();
      } else if (!this.open() && dialog.open) {
        dialog.close();
      }
    });

    // Field errors from the server (400) are shown under the matching fields.
    effect(() => {
      for (const [field, message] of Object.entries(this.fieldErrors())) {
        const control = this.form.get(field);
        control?.setErrors({ ...control.errors, server: message });
        control?.markAsTouched();
      }
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.save.emit({
      username: v.username.trim(),
      firstName: v.firstName.trim(),
      lastName: v.lastName.trim(),
      email: v.email.trim(),
    });
  }

  /** The first problem of a field, in plain words, or null. Shown only after the field was touched. */
  protected errorOf(field: keyof UserInput, label: string): string | null {
    const control = this.form.controls[field];
    if (!control.touched || !control.errors) {
      return null;
    }
    const e = control.errors;
    if (e['server']) return e['server'];
    if (e['required']) return `${label} is required.`;
    if (e['minlength']) return `${label} must have at least ${e['minlength'].requiredLength} characters.`;
    if (e['maxlength']) return `${label} can have at most ${e['maxlength'].requiredLength} characters.`;
    if (e['pattern']) return `${label} can have only letters, digits, dot, dash and underscore.`;
    if (e['email']) return 'Enter a valid email address.';
    return null;
  }

  /** Escape, the X, Close: the native "close" event tells the page. */
  protected onClose(): void {
    this.closed.emit();
  }
}
