import { Component, ElementRef, HostListener, computed, inject, input, output, signal } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

/** Top bar: logged-in user with a log out menu, the Language button and the board toggle. */
@Component({
  selector: 'app-topbar',
  templateUrl: './topbar.html',
  styleUrl: './topbar.css',
})
export class Topbar {
  private readonly auth = inject(AuthService);
  private readonly host: ElementRef<HTMLElement> = inject(ElementRef);

  readonly menuOpen = input(false);
  readonly boardOpen = input(true);
  readonly menuToggle = output<void>();
  readonly boardToggle = output<void>();

  protected readonly userMenuOpen = signal(false);
  protected readonly user = this.auth.currentUser;
  protected readonly fullName = computed(() => {
    const u = this.user();
    return u ? `${u.firstName} ${u.lastName}` : '';
  });
  protected readonly role = computed(() => this.user()?.roles[0] ?? '');
  /** Placeholder until the avatar photo is available. */
  protected readonly initials = computed(() => {
    const u = this.user();
    return u ? `${u.firstName.charAt(0)}${u.lastName.charAt(0)}`.toUpperCase() : '';
  });

  protected logout(): void {
    this.userMenuOpen.set(false);
    this.auth.logout();
  }

  @HostListener('document:click', ['$event'])
  protected closeOnOutsideClick(event: Event): void {
    if (!this.host.nativeElement.contains(event.target as Node)) {
      this.userMenuOpen.set(false);
    }
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    this.userMenuOpen.set(false);
  }
}
