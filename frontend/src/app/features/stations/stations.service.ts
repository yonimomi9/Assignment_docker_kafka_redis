import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Station, StationStatus } from './station.model';

/** HTTP only. The auth interceptor adds the token to these calls. */
@Injectable({ providedIn: 'root' })
export class StationsService {
  private readonly http = inject(HttpClient);

  getStations(status?: StationStatus): Observable<Station[]> {
    const params = status ? new HttpParams().set('status', status) : undefined;
    return this.http.get<Station[]>('/api/stations', { params });
  }
}
