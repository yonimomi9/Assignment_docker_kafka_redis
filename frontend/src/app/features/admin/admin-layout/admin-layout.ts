import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { PageHeader } from '../../../shared/ui/page-header/page-header';

interface AdminSection {
  label: string;
  path: string;
  /** The icon class from styles/icons.css. */
  icon: string;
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
    { label: 'Preferences', path: 'preferences', icon: 'icon-admin-preferences' },
    { label: 'Users', path: 'users', icon: 'icon-admin-users' },
    { label: 'Roles', path: 'roles', icon: 'icon-admin-roles' },
    { label: 'Maintenance', path: 'maintenance', icon: 'icon-admin-maintenance' },
    { label: 'ForeScout', path: 'forescout', icon: 'icon-admin-forescout' },
    { label: 'Policies - ForeScout', path: 'policies', icon: 'icon-admin-policies' },
    { label: 'Segments', path: 'segments', icon: 'icon-admin-segments' },
    { label: 'KeyCloak', path: 'keycloak', icon: 'icon-admin-keycloak' },
    { label: 'Cache', path: 'cache', icon: 'icon-admin-cache' },
    { label: 'Logs', path: 'logs', icon: 'icon-admin-logs' },
    // Not in the Figma design: added for the Kafka/Redis task. It reuses the speech-bubble icon of the top bar.
    { label: 'Notifications', path: 'notifications', icon: 'icon-speech-bubble' },
  ];
}
