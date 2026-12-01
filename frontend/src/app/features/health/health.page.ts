import { Component, inject, OnInit } from '@angular/core';
import { HealthStore } from './health.store';

@Component({
  selector: 'app-health-page',
  providers: [HealthStore],
  template: `
    <main class="box">
      <h1>Dashop</h1>
      <p>Server health: <strong [class]="store.status()">{{ store.status() }}</strong></p>
      <button type="button" (click)="store.load()">Check again</button>
    </main>
  `,
  styles: `
    .box { max-width: 360px; margin: 80px auto; padding: var(--space-6);
      background: var(--color-surface); border-radius: var(--radius-md); box-shadow: var(--shadow-card); }
    .ok { color: var(--color-success); }
    .error { color: var(--color-error); }
    button { font: inherit; padding: var(--space-2) var(--space-4); border: 0; cursor: pointer;
      border-radius: var(--radius-pill); background: var(--color-primary); color: var(--color-primary-contrast); }
  `,
})
export class HealthPage implements OnInit {
  protected readonly store = inject(HealthStore);

  ngOnInit(): void {
    this.store.load();
  }
}
