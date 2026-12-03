import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { PageHeader } from '../../../shared/ui/page-header/page-header';

interface AdminSection {
  label: string;
  path: string;
}

/**
 * The frame of every Admin settings page: title, breadcrumb, the sub-menu on the left and the chosen section on
 * the right (router-outlet). Only Users has a design; the other sections open the existing stub page.
 */
@Component({
  selector: 'app-admin-layout',
  imports: [PageHeader, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './admin-layout.html',
  styleUrl: './admin-layout.css',
})
export class AdminLayout {
  /** The sub-menu of the design, with the typos fixed ("Cahce", "KeyCloack"). */
  protected readonly sections: AdminSection[] = [
    { label: 'Preferences', path: 'preferences' },
    { label: 'Users', path: 'users' },
    { label: 'Roles', path: 'roles' },
    { label: 'Maintenance', path: 'maintenance' },
    { label: 'ForeScout', path: 'forescout' },
    { label: 'Policies - ForeScout', path: 'policies' },
    { label: 'Segments', path: 'segments' },
    { label: 'KeyCloak', path: 'keycloak' },
    { label: 'Cache', path: 'cache' },
    { label: 'Logs', path: 'logs' },
  ];
}
