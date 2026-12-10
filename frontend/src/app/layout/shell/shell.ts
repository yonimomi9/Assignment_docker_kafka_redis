import { Component, HostListener, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { NotificationHubService } from '../../core/notifications/notification-hub.service';
import { MessageBoard } from '../message-board/message-board';
import { Sidebar } from '../sidebar/sidebar';
import { Toasts } from '../toast/toast';
import { Topbar } from '../topbar/topbar';

/** The frame around every logged-in screen: sidebar, top bar, content, the message board and the live toasts. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, Sidebar, Topbar, MessageBoard, Toasts],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
})
export class Shell implements OnInit, OnDestroy {
  private readonly hub = inject(NotificationHubService);

  /** Narrow screens: the sidebar is a drawer that this signal opens. */
  protected readonly menuOpen = signal(false);
  /** The board starts open on wide screens and closed on narrow ones (where it covers the page). */
  protected readonly boardOpen = signal(window.matchMedia('(min-width: 901px)').matches);

  // The shell only exists while a user is logged in, so the live connection lives exactly as long as the login.
  ngOnInit(): void {
    this.hub.start();
  }

  ngOnDestroy(): void {
    this.hub.stop();
  }

  @HostListener('document:keydown.escape')
  protected closePanels(): void {
    this.menuOpen.set(false);
    if (!window.matchMedia('(min-width: 901px)').matches) {
      this.boardOpen.set(false);
    }
  }
}
