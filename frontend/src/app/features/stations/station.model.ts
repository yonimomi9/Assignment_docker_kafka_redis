export type StationStatus = 'Blocked' | 'Released';

/** Same fields as StationDto in the API. releasedUntil is an ISO date string. */
export interface Station {
  id: number;
  mac: string;
  ip: string;
  switchDetails: string;
  operatingSystem: string;
  faculty: string;
  blockType: string;
  status: StationStatus;
  releasedUntil: string | null;
}

/** The columns the API can sort by. The values are the exact names the API accepts. */
export type StationSortBy = 'mac' | 'ip' | 'switchDetails' | 'operatingSystem' | 'faculty' | 'blockType';

export type SortDirection = 'asc' | 'desc';

/** The two durations of the design: "10 Hours" and "1 hour". */
export type ReleaseHours = 1 | 10;

/** Answer of POST /api/stations/release. */
export interface ReleaseResult {
  releasedCount: number;
  skippedIds: number[];
}
