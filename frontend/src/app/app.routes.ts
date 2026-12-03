import { Routes } from '@angular/router';
import { adminGuard } from './core/auth/admin.guard';
import { authGuard } from './core/auth/auth.guard';

// Pages that do not exist yet use the temporary stub page. Each later stage swaps its own route.
const stub = () => import('./features/stub/stub.page').then((m) => m.StubPage);

const stations = () => import('./features/stations/stations.page').then((m) => m.StationsPage);

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/login/login.page').then((m) => m.LoginPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell/shell').then((m) => m.Shell),
    children: [
      { path: 'home', loadComponent: stub, data: { title: 'Home' } },
      { path: 'tasks', loadComponent: stub, data: { title: 'Tasks' } },
      { path: 'stations', pathMatch: 'full', redirectTo: 'stations/blocked' },
      { path: 'stations/blocked', loadComponent: stations, data: { title: 'Stations', status: 'Blocked' } },
      { path: 'stations/released', loadComponent: stations, data: { title: 'Stations', status: 'Released' } },
      { path: 'admin', pathMatch: 'full', redirectTo: 'admin/users' },
      {
        path: 'admin/users',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/users/users.page').then((m) => m.UsersPage),
        data: { title: 'Admin settings' },
      },
      { path: 'admin/:section', canActivate: [adminGuard], loadComponent: stub, data: { title: 'Admin settings' } },
      { path: '', pathMatch: 'full', redirectTo: '/stations' },
      { path: '**', redirectTo: '/stations' },
    ],
  },
];
