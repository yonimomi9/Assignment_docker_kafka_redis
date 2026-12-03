/** The message types the API sends. All are seeded samples; Segment, Error and Success are display only. */
export type MessageType = 'StationReleased' | 'StationsBlocked' | 'User' | 'Segment' | 'Error' | 'Success';

/** One row of GET /api/messages. createdAt is a UTC ISO string. */
export interface BoardMessage {
  id: number;
  type: MessageType;
  text: string;
  createdAt: string;
}
