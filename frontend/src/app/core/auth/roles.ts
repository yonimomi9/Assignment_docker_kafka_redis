import { User } from './auth.models';

/** Role names, same as the API. */
const ADMIN_ROLE = 'Admin';

/** True when the user is logged in and has the Admin role. The one place that checks it. */
export const isAdmin = (user: User | null | undefined): boolean => user?.roles.includes(ADMIN_ROLE) ?? false;
