import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

/** Temporary (Stage 1): a protected landing page that shows who is logged in. Replaced in Stage 2/8. */
@Component({
  selector: 'app-home-page',
  templateUrl: './home.page.html',
  styleUrl: './home.page.css',
})
export class HomePage {
  protected readonly auth = inject(AuthService);
}
