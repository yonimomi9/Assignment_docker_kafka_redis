import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ReleaseHours, ReleaseResult, SortDirection, Station, StationSortBy, StationStatus } from './station.model';

/** HTTP only. The auth interceptor adds the token to these calls. */
@Injectable({ providedIn: 'root' })
export class StationsService {
  private readonly http = inject(HttpClient);

  /** Sends each parameter only when it has a value, so the URL has no empty parameters. */
  getStations(
    status?: StationStatus,
    search?: string,
    sortBy?: StationSortBy,
    sortDir?: SortDirection,
  ): Observable<Station[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    const text = search?.trim();
    if (text) {
      params = params.set('search', text);
    }
    if (sortBy) {
      params = params.set('sortBy', sortBy);
      if (sortDir) {
        params = params.set('sortDir', sortDir);
      }
    }
    return this.http.get<Station[]>('/api/stations', { params });
  }

  /**
   * Releases the given stations for 1 or 10 hours, counted from now. A Blocked station becomes Released and a Released
   * one is renewed (its end time is replaced, even by an earlier one). The API skips only ids that do not exist.
   */
  releaseStations(ids: number[], hours: ReleaseHours): Observable<ReleaseResult> {
    return this.http.post<ReleaseResult>('/api/stations/release', { ids, hours });
  }
}
