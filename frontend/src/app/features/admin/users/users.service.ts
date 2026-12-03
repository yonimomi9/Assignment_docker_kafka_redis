import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedUsers, UserInput, UserRow, UsersQuery } from './user.model';

/** HTTP only. The auth interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);

  /** Sends each parameter only when it has a value, so the URL has no empty parameters. */
  getUsers(query: UsersQuery = {}): Observable<PagedUsers> {
    let params = new HttpParams();
    const search = query.search?.trim();
    if (search) {
      params = params.set('search', search);
    }
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
    }
    if (query.sortDir) {
      params = params.set('sortDir', query.sortDir);
    }
    if (query.page) {
      params = params.set('page', query.page);
    }
    if (query.pageSize) {
      params = params.set('pageSize', query.pageSize);
    }
    return this.http.get<PagedUsers>('/api/users', { params });
  }

  /** POST /api/users. The server gives the new user the initial password. */
  createUser(input: UserInput): Observable<UserRow> {
    return this.http.post<UserRow>('/api/users', input);
  }

  /** PUT /api/users/{id}. Roles are not sent, so the server keeps them. */
  updateUser(id: number, input: UserInput): Observable<UserRow> {
    return this.http.put<UserRow>(`/api/users/${id}`, input);
  }

  /** DELETE /api/users/{id}. */
  removeUser(id: number): Observable<void> {
    return this.http.delete<void>(`/api/users/${id}`);
  }
}
