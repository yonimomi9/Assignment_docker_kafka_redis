import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { isAdmin } from './roles';

/** Lets only Admin users through. Others are sent to the stations list. */
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return isAdmin(auth.currentUser()) ? true : router.createUrlTree(['/stations']);
};
