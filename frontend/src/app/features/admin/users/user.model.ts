import { User } from '../../../core/auth/auth.models';

/**
 * A row of the users list. The API sends the same UserDto as at login (id, username, firstName, lastName,
 * email, roles), so the auth User type is reused instead of a second copy.
 */
export type UserRow = User;

/** Only Username has a sort arrow in the design. */
export type UserSortBy = 'username';
export type UserSortDirection = 'asc' | 'desc';

/** The "Show" dropdown values the API accepts. */
export type UserPageSize = 10 | 25 | 50 | 100;
export const USER_PAGE_SIZES: readonly UserPageSize[] = [10, 25, 50, 100];

/** What the list asks for. Every field is optional: the API uses its defaults for the missing ones. */
export interface UsersQuery {
  search?: string;
  sortBy?: UserSortBy;
  sortDir?: UserSortDirection;
  page?: number;
  pageSize?: UserPageSize;
}

/** The fields of the Add / Edit dialog (05-edit-user.png). Roles and segments are not edited (no design). */
export interface UserInput {
  username: string;
  firstName: string;
  lastName: string;
  email: string;
}

/** Field errors from the server, keyed by the form field name (username, firstName, lastName, email). */
export type UserFieldErrors = Partial<Record<keyof UserInput, string>>;

/** Answer of GET /api/users. totalCount counts every match, on all pages. */
export interface PagedUsers {
  items: UserRow[];
  totalCount: number;
  page: number;
  pageSize: number;
}
