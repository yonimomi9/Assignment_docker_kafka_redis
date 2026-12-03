import { Component, inject, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { isAdmin } from '../../core/auth/roles';

/** Main navigation. A narrow icon column on wide screens, a drawer with labels on narrow ones. */
@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css',
})
export class Sidebar {
  private readonly auth = inject(AuthService);

  readonly open = input(false);
  readonly navigated = output<void>();

  protected readonly isAdmin = () => isAdmin(this.auth.currentUser());
}
