**DASHOP – Architecture**

A fullstack site: an ASP.NET Core (.NET 10) server, an Angular 22 client, MySQL for the data (EF Core) and sample data on first start (no real NAC logic).

# Layers

**Server (backend/Dashop.Api)**
- **Controllers:** HTTP only. They receive and return DTOs; entities never leave the API.
- **Services:** the logic of each screen (releasing a station, user rules). They depend only on interfaces.
- **Repositories:** data access through EF Core. They are singletons, so each operation takes a new `DashopDbContext` from a factory.
- **Models:** the entities hold their own rules (`Station.Release`, `Station.Block`), with private setters.
- **DI:** constructor injection only; everything is registered in `ServiceCollectionExtensions`.
- **Errors:** one middleware returns ProblemDetails. Validation with Data Annotations on the DTOs.

**Client (frontend/src/app)**
- **Component:** displays only and never makes HTTP calls.
- **Store:** the screen state in signals, provided at page level.
- **Service:** HttpClient calls only.
- **core/auth:** `AuthService` (a `currentUser` signal), the interceptor and the guards.

# Request flow

`Component → Store → Service → API → Controller → Service → Repository → MySQL`

The page always calls the relative URL `/api/...`, so there is no CORS. In development the Angular proxy forwards `/api` from port 4200 to 5080. In Docker, nginx in the `web` container forwards `/api` to `api:8080` (the address comes from the `API_UPSTREAM` variable) and serves `index.html` for the Angular routes.

# Authentication and roles

- Login returns a JWT (60 minutes). The interceptor adds it to every request and logs the user out on a 401 response.
- `authGuard` protects all pages, and `adminGuard` protects Admin settings.
- Two roles: Admin sees everything, Operator has no Admin settings. The server returns 403 to an Operator on user management and on creating, changing or removing stations and messages. A missing or bad token gets 401. Both are ProblemDetails.

# API

| Method | Route | Access | Notes |
|---|---|---|---|
| POST | /api/auth/login | public | email, password → token and user details. 401 if wrong |
| GET | /api/stations | logged in | status, search, sortBy, sortDir. An expired release goes back to Blocked |
| GET | /api/stations/{id} | logged in | also applies expiry. 404 |
| POST | /api/stations | Admin | mac, ip, switchDetails, operatingSystem, faculty, blockType. Starts Blocked. 201 / 409 |
| PUT | /api/stations/{id} | Admin | the same fields; status and release time stay. 404 / 409 |
| DELETE | /api/stations/{id} | Admin | 204. 404 |
| POST | /api/stations/release | logged in | ids, hours (1 or 10). Also renews an existing release |
| GET | /api/users | Admin | search, sortBy, sortDir, page, pageSize → items, totalCount |
| GET | /api/users/{id} | Admin | 404 |
| POST | /api/users | Admin | username, firstName, lastName, email. 409 if not unique |
| PUT | /api/users/{id} | Admin | the same fields plus optional roles. 404 / 409 |
| DELETE | /api/users/{id} | Admin | 204. 409 for yourself or the last Admin |
| GET | /api/messages | logged in | limit (1-100) |
| GET | /api/messages/{id} | logged in | 404 |
| POST | /api/messages | Admin | type, text. The server sets id and createdAt. 201 |
| PUT | /api/messages/{id} | Admin | type, text; createdAt stays. 404 |
| DELETE | /api/messages/{id} | Admin | 204. 404 |
| POST | /api/notifications | Admin | title, body, severity (`Info`, `Warning`, `Critical`). The server adds id, createdAt and sentBy. 202 once Kafka confirmed it. 503 if Kafka is down |
| GET | /api/notifications | Admin | The last 20 from Redis, newest first. 503 if Redis is down |

# Data (MySQL)

- Tables `users`, `stations` and `messages`, mapped in `Infrastructure/Database/DashopDbContext`. Unique: username, email, MAC.
- Roles and segments are JSON columns, enums are stored as words, times are UTC `datetime(6)`.
- `DatabaseInitializer` applies the migrations and fills empty tables at startup, holding a MySQL named lock so replicas do not do it twice.
- At most 200 messages are kept.

# Notifications (Kafka and Redis)

`POST /api/notifications` → Kafka topic `admin-notifications` → `NotificationConsumer` (a BackgroundService in the API) → Redis list `dashop:notifications` → `GET /api/notifications`.

- The producer waits for Kafka's confirmation. The consumer reads from the beginning when its group `dashop-notifications` is new, saves with LPUSH + LTRIM (20 items), and commits the offset only after the save.
- A bad message is logged and skipped. A Kafka or Redis outage is retried; the loop never exits and the API keeps running.
- The topic is created by the first send (auto-create), so a clean clone needs no manual step.

# Docker

`docker compose up --build` starts kafka, kafka-ui, redis, mysql, api and web. The api waits for healthy kafka, redis and mysql. Addresses and secrets come from environment variables (`.env` holds development-only values). The database lives in the `mysql-data` volume.
