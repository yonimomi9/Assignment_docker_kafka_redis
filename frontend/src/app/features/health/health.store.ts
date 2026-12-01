import { Injectable, inject, signal } from '@angular/core';
import { HealthService } from './health.service';

@Injectable()
export class HealthStore {
  private readonly service = inject(HealthService);

  readonly status = signal<'loading' | 'ok' | 'error'>('loading');

  load(): void {
    this.status.set('loading');
    this.service.check().subscribe({
      next: (r) => this.status.set(r.status === 'ok' ? 'ok' : 'error'),
      error: () => this.status.set('error'),
    });
  }
}
