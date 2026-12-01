import { Injectable } from '@angular/core';
import { LoginResponse } from './auth.models';

const KEY = 'dashop.auth';

/** The only place that touches localStorage for the login session. */
@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  save(session: LoginResponse): void {
    localStorage.setItem(KEY, JSON.stringify(session));
  }

  /** Returns the saved session, or null if none, broken, or expired. */
  load(): LoginResponse | null {
    const raw = localStorage.getItem(KEY);
    if (!raw) {
      return null;
    }

    try {
      const session = JSON.parse(raw) as LoginResponse;
      if (!session.token || !session.user || new Date(session.expiresAt).getTime() <= Date.now()) {
        this.clear();
        return null;
      }
      return session;
    } catch {
      this.clear();
      return null;
    }
  }

  clear(): void {
    localStorage.removeItem(KEY);
  }
}
