import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { NotificationInput, NotificationItem } from './notification.model';

/** HTTP only. The auth interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly http = inject(HttpClient);

  /** POST /api/notifications. 202 = Kafka accepted it. It is not in the stored list yet (the consumer does that). */
  send(input: NotificationInput): Observable<NotificationItem> {
    return this.http.post<NotificationItem>('/api/notifications', input);
  }

  /** GET /api/notifications: the stored list from Redis, newest first, at most 20. */
  getLatest(): Observable<NotificationItem[]> {
    return this.http.get<NotificationItem[]>('/api/notifications');
  }
}
