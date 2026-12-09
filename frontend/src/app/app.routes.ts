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
      {
        // Admin settings: one layout (title, breadcrumb, sub-menu) with the chosen section inside it.
        path: 'admin',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/admin-layout/admin-layout').then((m) => m.AdminLayout),
        data: { title: 'Admin settings' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'users' },
          { path: 'users', loadComponent: () => import('./features/admin/users/users.page').then((m) => m.UsersPage) },
          {
            path: 'notifications',
            loadComponent: () =>
              import('./features/admin/notifications/notifications.page').then((m) => m.NotificationsPage),
          },
          // Sections without a design stay stubs (Rule 10). No title: the layout already shows "Admin settings".
          { path: ':section', loadComponent: stub, data: { title: '' } },
        ],
      },
      { path: '', pathMatch: 'full', redirectTo: '/stations' },
      { path: '**', redirectTo: '/stations' },
    ],
  },
];
