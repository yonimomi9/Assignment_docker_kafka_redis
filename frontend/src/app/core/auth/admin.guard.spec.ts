import { provideHttpClient } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { adminGuard } from './admin.guard';
import { User } from './auth.models';
import { AuthService } from './auth.service';

function runGuard(user: User | null): boolean | UrlTree {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      { provide: AuthService, useValue: { currentUser: signal(user) } },
    ],
  });
  return TestBed.runInInjectionContext(
    () => adminGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot) as boolean | UrlTree,
  );
}

const person = (roles: string[]): User => ({
  id: 1,
  username: 'u',
  firstName: 'A',
  lastName: 'B',
  email: 'a@b.c',
  roles,
});

describe('adminGuard', () => {
  it('lets an Admin through', () => {
    expect(runGuard(person(['Admin']))).toBe(true);
  });

  it('sends an Operator to /stations', () => {
    const result = runGuard(person(['Operator']));
    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toBe('/stations');
  });

  it('sends nobody to /stations', () => {
    expect((runGuard(null) as UrlTree).toString()).toBe('/stations');
  });
});
