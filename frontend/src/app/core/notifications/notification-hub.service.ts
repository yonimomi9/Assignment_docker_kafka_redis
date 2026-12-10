import { Injectable, inject } from '@angular/core';
import { HttpTransportType, HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { AuthService } from '../auth/auth.service';
import { Toast, ToastSeverity, ToastStore } from './toast.store';

/** The URL on the page's own address: nginx (or the dev proxy) forwards it to the API. */
const HUB_URL = '/hubs/notifications';

/** Pauses between reconnect attempts after the connection was lost; the last value repeats for ever. */
const RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000, 30000];

/** Pause between tries when the very first connection fails (SignalR does not retry that one by itself). */
const FIRST_CONNECT_RETRY_MS = 5000;

const SEVERITIES: readonly string[] = ['Info', 'Warning', 'Critical'];

/**
 * The live connection to the API's hub. The shell starts it when a user is logged in and stops it on log out.
 * Each "notification" event becomes a toast. A connection problem is only written to the console: the app goes on.
 */
@Injectable({ providedIn: 'root' })
export class NotificationHubService {
  private readonly auth = inject(AuthService);
  private readonly toasts = inject(ToastStore);

  private connection: HubConnection | null = null;

  start(): void {
    if (this.connection) {
      return;
    }

    const connection = new HubConnectionBuilder()
      // SignalR asks for the token at every connect and every reconnect, so it always sends the current one.
      // For a WebSocket it puts it in the URL (?access_token=...), because a browser cannot add a header there.
      // WebSocket only, and no "negotiate" request. With several API replicas, negotiate and the WebSocket could land on
      // different replicas, and the second one answers 404. One request cannot land on the wrong replica; and a WebSocket,
      // once open, stays on its replica. The price: no fallback to SSE or long polling if WebSockets are blocked.
      .withUrl(HUB_URL, {
        accessTokenFactory: () => this.auth.token() ?? '',
        skipNegotiation: true,
        transport: HttpTransportType.WebSockets,
      })
      // After a lost connection: try again after 0 s, 2 s, 5 s, 10 s, then every 30 s.
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (context) =>
          RECONNECT_DELAYS_MS[Math.min(context.previousRetryCount, RECONNECT_DELAYS_MS.length - 1)],
      })
      .configureLogging(LogLevel.None)
      .build();

    connection.on('notification', (payload: unknown) => this.onNotification(payload));
    connection.onreconnecting(() => console.debug('Live notifications: connection lost, reconnecting...'));
    connection.onreconnected(() => console.debug('Live notifications: connected again.'));
    connection.onclose(() => console.debug('Live notifications: connection closed.'));

    this.connection = connection;
    void this.connect(connection);
  }

  stop(): void {
    const connection = this.connection;
    this.connection = null; // also ends the first-connect loop below
    this.toasts.clear();
    connection?.stop().catch(() => undefined);
  }

  /** The first connection. Until it works, try again every few seconds (for example the API is still starting). */
  private async connect(connection: HubConnection): Promise<void> {
    while (this.connection === connection) {
      try {
        await connection.start();
        console.debug('Live notifications: connected.');
        return;
      } catch (error) {
        console.warn('Live notifications: could not connect, will try again.', error);
        await new Promise((resolve) => setTimeout(resolve, FIRST_CONNECT_RETRY_MS));
      }
    }
  }

  private onNotification(payload: unknown): void {
    const toast = toToast(payload);
    if (toast) {
      this.toasts.show(toast);
    }
  }
}

/** Accepts only what looks like a notification. Anything else is ignored (the app never breaks on a strange event). */
function toToast(payload: unknown): Toast | null {
  const p = payload as Partial<Record<keyof Toast, unknown>> | null;
  if (!p || typeof p.id !== 'string' || typeof p.title !== 'string' || typeof p.body !== 'string') {
    return null;
  }

  const severity = (typeof p.severity === 'string' && SEVERITIES.includes(p.severity) ? p.severity : 'Info') as ToastSeverity;
  return { id: p.id, title: p.title, body: p.body, severity };
}
