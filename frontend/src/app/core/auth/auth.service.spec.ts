import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LoginResponse } from './auth.models';
import { AuthService } from './auth.service';

const response: LoginResponse = {
  token: 'abc',
  expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
  user: { id: 1, username: 'israel', firstName: 'Israel', lastName: 'Israeli', email: 'i@x.com', roles: ['Admin'] },
};

describe('AuthService', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('starts logged out', () => {
    expect(TestBed.inject(AuthService).isLoggedIn()).toBe(false);
  });

  it('login stores the session and sets currentUser', () => {
    const auth = TestBed.inject(AuthService);
    const http = TestBed.inject(HttpTestingController);

    auth.login({ email: 'i@x.com', password: 'pw' }).subscribe();
    http.expectOne('/api/auth/login').flush(response);

    expect(auth.currentUser()?.username).toBe('israel');
    expect(auth.token()).toBe('abc');
    expect(localStorage.getItem('dashop.auth')).not.toBeNull();
  });

  it('restores a saved session after a reload', () => {
    localStorage.setItem('dashop.auth', JSON.stringify(response));
    expect(TestBed.inject(AuthService).currentUser()?.username).toBe('israel');
  });

  it('ignores an expired saved session', () => {
    localStorage.setItem('dashop.auth', JSON.stringify({ ...response, expiresAt: new Date(Date.now() - 1000).toISOString() }));
    expect(TestBed.inject(AuthService).isLoggedIn()).toBe(false);
  });
});
