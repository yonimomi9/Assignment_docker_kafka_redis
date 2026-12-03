import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { LoginRequest, LoginResponse, User } from './auth.models';
import { TokenStorageService } from './token-storage.service';

/** Global login state. Other code reads currentUser() and token(). */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly storage = inject(TokenStorageService);
  private readonly router = inject(Router);

  private readonly session = signal<LoginResponse | null>(this.storage.load());

  readonly currentUser = computed<User | null>(() => this.session()?.user ?? null);
  readonly token = computed<string | null>(() => this.session()?.token ?? null);
  readonly isLoggedIn = computed(() => this.session() !== null);

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((response) => {
        this.storage.save(response);
        this.session.set(response);
      }),
    );
  }

  logout(): void {
    this.storage.clear();
    this.session.set(null);
    void this.router.navigate(['/login']);
  }
}
