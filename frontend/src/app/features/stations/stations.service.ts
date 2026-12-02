import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Station, StationStatus } from './station.model';

/** HTTP only. The auth interceptor adds the token to these calls. */
@Injectable({ providedIn: 'root' })
export class StationsService {
  private readonly http = inject(HttpClient);

  /** Sends status and search only when they have a value, so the URL has no empty parameters. */
  getStations(status?: StationStatus, search?: string): Observable<Station[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    const text = search?.trim();
    if (text) {
      params = params.set('search', text);
    }
    return this.http.get<Station[]>('/api/stations', { params });
  }
}
