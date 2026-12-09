/** The three values the API accepts. It is case-sensitive: "info" is refused. */
export const NOTIFICATION_SEVERITIES = ['Info', 'Warning', 'Critical'] as const;
export type NotificationSeverity = (typeof NOTIFICATION_SEVERITIES)[number];

/** Same limits as the API (CreateNotificationRequest). */
export const NOTIFICATION_TITLE_MAX = 100;
export const NOTIFICATION_BODY_MAX = 1000;

/** What the form sends. The server adds id, createdAt and sentBy. */
export interface NotificationInput {
  title: string;
  body: string;
  severity: NotificationSeverity;
}

/** A notification as the API sends it back (the 202 answer of POST /api/notifications). */
export interface NotificationItem {
  id: string;
  title: string;
  body: string;
  severity: NotificationSeverity;
  createdAt: string;
  sentBy: string;
}
