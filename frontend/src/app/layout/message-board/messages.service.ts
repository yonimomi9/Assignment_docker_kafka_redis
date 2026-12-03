import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { BoardMessage } from './message.model';

/** HTTP only. The auth interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class MessagesService {
  private readonly http = inject(HttpClient);

  /** Newest first. The server uses its default limit (50). */
  getMessages(): Observable<BoardMessage[]> {
    return this.http.get<BoardMessage[]>('/api/messages');
  }
}
