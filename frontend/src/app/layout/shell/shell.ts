import { Component, HostListener, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { MessageBoard } from '../message-board/message-board';
import { Sidebar } from '../sidebar/sidebar';
import { Topbar } from '../topbar/topbar';

/** The frame around every logged-in screen: sidebar, top bar, content and the message board. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, Sidebar, Topbar, MessageBoard],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
})
export class Shell {
  /** Narrow screens: the sidebar is a drawer that this signal opens. */
  protected readonly menuOpen = signal(false);
  /** The board starts open on wide screens and closed on narrow ones (where it covers the page). */
  protected readonly boardOpen = signal(window.matchMedia('(min-width: 901px)').matches);

  @HostListener('document:keydown.escape')
  protected closePanels(): void {
    this.menuOpen.set(false);
    if (!window.matchMedia('(min-width: 901px)').matches) {
      this.boardOpen.set(false);
    }
  }
}
