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

/** Auto-refresh period in seconds. 0 means Off. */
export type RefreshSeconds = 0 | 10 | 30 | 60;

/** A column the user can show or hide. The key is also the name of the Station field and of the ?sortBy= value. */
export interface StationColumn {
  key: StationSortBy;
  label: string;
}

/** All the columns that can be customized, in table order. The row checkbox, chevron, "..." and Release time are not in this list. */
export const STATION_COLUMNS: readonly StationColumn[] = [
  { key: 'mac', label: 'Mac' },
  { key: 'ip', label: 'IP' },
  { key: 'switchDetails', label: 'Switch details' },
  { key: 'operatingSystem', label: 'Operating system' },
  { key: 'faculty', label: 'Faculty' },
  { key: 'blockType', label: 'Block type' },
];
