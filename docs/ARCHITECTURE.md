**DASHOP – Architecture**

A fullstack site: an ASP.NET Core (.NET 10) server, an Angular 22 client, and sample data in JSON files (no database and no real NAC logic).

# Layers

**Server (backend/Dashop.Api)**
- **Controllers:** HTTP only. They receive and return DTOs; entities never leave the API.
- **Services:** the logic of each screen (releasing a station, user rules). They depend only on interfaces.
- **Repositories:** data access through `JsonFileStore<T>` (a lock and an atomic write per file).
- **Models:** the entities hold their own rules (`Station.Release`, `Station.Block`), with private setters.
- **DI:** constructor injection only; everything is registered in `ServiceCollectionExtensions`.
- **Errors:** one middleware returns ProblemDetails. Validation with Data Annotations on the DTOs.

**Client (frontend/src/app)**
- **Component:** displays only and never makes HTTP calls.
- **Store:** the screen state in signals, provided at page level.
- **Service:** HttpClient calls only.
- **core/auth:** `AuthService` (a `currentUser` signal), the interceptor and the guards.

# Request flow

`Component → Store → Service → API → Controller → Service → Repository → JSON file`

In development the Angular proxy forwards `/api` from port 4200 to 5080, so there is no CORS.

# Authentication and roles

- Login returns a JWT (60 minutes). The interceptor adds it to every request and logs the user out on a 401 response.
- `authGuard` protects all pages, and `adminGuard` protects Admin settings.
- Two roles: Admin sees everything, Operator has no Admin settings. The server returns 403 to an Operator on user management.

# API

| Method | Route | Access | Notes |
|---|---|---|---|
| POST | /api/auth/login | public | email, password → token and user details. 401 if wrong |
| GET | /api/stations | logged in | status, search, sortBy, sortDir. An expired release goes back to Blocked |
| POST | /api/stations/release | logged in | ids, hours (1 or 10). Also renews an existing release |
| GET | /api/users | Admin | search, sortBy, sortDir, page, pageSize → items, totalCount |
| POST | /api/users | Admin | username, firstName, lastName, email. 409 if not unique |
| PUT | /api/users/{id} | Admin | the same fields plus optional roles. 404 / 409 |
| DELETE | /api/users/{id} | Admin | 204. 409 for yourself or the last Admin |
| GET | /api/messages | logged in | limit (1-100). Sample messages, read-only |
