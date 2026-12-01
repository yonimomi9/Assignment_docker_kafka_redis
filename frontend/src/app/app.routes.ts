import { Routes } from '@angular/router';

export const routes: Routes = [
  // Temporary Stage 0 page. Replaced by real routes from Stage 1 on.
  {
    path: '',
    loadComponent: () => import('./features/health/health.page').then((m) => m.HealthPage),
  },
];
