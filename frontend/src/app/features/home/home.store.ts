import { DestroyRef, Injectable, WritableSignal, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { isAdmin } from '../../core/auth/roles';
import { NotificationItem } from '../admin/notifications/notification.model';
import { NotificationsService } from '../admin/notifications/notifications.service';
import { UsersService } from '../admin/users/users.service';
import { StationsService } from '../stations/stations.service';

/** What one card shows: still loading, failed, or the data. */
export interface CardState<T> {
  data: T | null;
  loading: boolean;
  failed: boolean;
}

export interface StationCounts {
  blocked: number;
  released: number;
}

const LATEST_COUNT = 5;

const loadingState = <T>(): CardState<T> => ({ data: null, loading: true, failed: false });

/** State of the Home page. Provided by the page, so the numbers are loaded again on every visit. */
@Injectable()
export class HomeStore {
  private readonly stationsService = inject(StationsService);
  private readonly usersService = inject(UsersService);
  private readonly notificationsService = inject(NotificationsService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly _stations = signal(loadingState<StationCounts>());
  private readonly _userCount = signal(loadingState<number>());
  private readonly _notifications = signal(loadingState<NotificationItem[]>());

  readonly stations = this._stations.asReadonly();
  readonly userCount = this._userCount.asReadonly();
  readonly notifications = this._notifications.asReadonly();

  /** The users and notifications endpoints are Admin only, so nobody else may even ask. */
  readonly isAdmin = isAdmin(this.auth.currentUser());

  /** Each card has its own request and state, so one failure leaves the other cards working. */
  load(): void {
    this.fill(
      this._stations,
      this.stationsService.getStations().pipe(
        map((stations) => ({
          blocked: stations.filter((s) => s.status === 'Blocked').length,
          released: stations.filter((s) => s.status === 'Released').length,
        })),
      ),
    );
    if (!this.isAdmin) {
      return;
    }
    // Only totalCount is needed, so the smallest page is asked for.
    this.fill(this._userCount, this.usersService.getUsers({ pageSize: 10 }).pipe(map((page) => page.totalCount)));
    this.fill(
      this._notifications,
      this.notificationsService.getLatest().pipe(map((items) => items.slice(0, LATEST_COUNT))),
    );
  }

  private fill<T>(target: WritableSignal<CardState<T>>, request: Observable<T>): void {
    target.set(loadingState<T>());
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (data) => target.set({ data, loading: false, failed: false }),
      error: () => target.set({ data: null, loading: false, failed: true }),
    });
  }
}
