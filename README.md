# DASHOP

DASHOP is a fullstack course project: an admin dashboard in the style of a network access control (NAC) system. It has a login screen, a stations table (blocked and temporarily released devices), user administration and a message board.

The goal is a **correct fullstack structure**: layers, dependency injection and a real client-server integration. It is **not** a real NAC system:

- "Blocked" and "Released" are only a status field in a JSON file. Nothing touches a real network.
- All data is sample data, stored in JSON files. There is no database and no Docker.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Node.js 26 and npm 11

## Run it

Open two terminals from the repository root.

**1. Backend** (ASP.NET Core Web API, http://localhost:5080)

```
cd backend/Dashop.Api
dotnet run
```

On the first run it creates the sample data files (see [Data](#data)).

**2. Frontend** (Angular, http://localhost:4200)

```
cd frontend
npm install
npm start
```

Open http://localhost:4200 and log in.

`npm start` runs `ng serve` with `proxy.conf.json`. The dev server forwards every `/api` call to `http://localhost:5080`, so the browser only talks to one origin and no CORS setup is needed.

## Logins

| Role | Email | Password |
|---|---|---|
| Admin | `israelisrael@gmail.com` | `Dashop123!` |
| Operator (no Admin settings) | `operator@dashop.local` | `Dashop123!` |

- The password is the seed password `Seed:InitialPassword` in `backend/Dashop.Api/appsettings.json`. New users created in the app get the same initial password.
- The JWT signing key (`Jwt:Key`) and the seed password in `appsettings.json` are **for development only**.
- Override them with environment variables, without changing any code, for example `Jwt__Key` and `Seed__InitialPassword`.
- A token is valid for 60 minutes (`Jwt:ExpiresMinutes`).

## Data

- The backend keeps its data in `backend/Dashop.Api/Data/`:
  - `users.json`: 8 users;
  - `stations.json`: 25 stations;
  - `messages.json`: 8 board messages.
- Seeders create each file with sample data when the API starts and the file does not exist. The files are git-ignored.
- **To reset:** stop the API, delete the `.json` files in `backend/Dashop.Api/Data/`, and start the API again.

## Features

- **Login** with JWT. Every route except login needs a token. The client logs out by itself on a 401 response.
- **Stations:**
  - Blocked and Temporarily released tabs, with search and sorting by any column (done by the server).
  - Customize columns, saved in the browser.
  - Auto refresh (off, or every 10 s, 30 s or 1 min) plus a Refresh button.
  - Select stations and release them for 1 or 10 hours. Releasing a station that is already released renews it.
  - The Released tab shows a live countdown. When a release ends, the station goes back to Blocked.
- **Admin settings → Users** (Admin only):
  - Search, sort by username, page size 10/25/50/100.
  - Add, Edit and Remove dialogs.
  - Username and email must be unique. You cannot remove yourself or the last Admin.
- **Message board:** a side panel with the Messages and Advanced tabs. It can be hidden with "Hide board".
- **Errors:** the API answers every error as RFC 7807 ProblemDetails (400, 401, 403, 404, 409, 500).
- **Responsive:**
  - On wide screens the layout is fixed and only the tables scroll.
  - On narrow screens the menu becomes a drawer and the page scrolls.
  - Usable down to 360 px wide.

## Architecture

```
Backend:  Controller -> Service -> Repository -> JsonFileStore<T> (one JSON file each)
Frontend: Component  -> Store (signals) -> Service (HttpClient) -> API
```

- **Backend layers:**
  - Each layer depends only on the interface of the layer below it, through constructor injection. All registration is in `Extensions/ServiceCollectionExtensions.cs`.
  - Controllers only handle HTTP.
  - Services hold the use cases.
  - Entities (`Station`, `User`) hold their own rules and have private setters.
  - `JsonFileStore<T>` locks each file and writes atomically (a temp file, then a replace).
- **DTOs vs entities:**
  - Controllers receive and return DTOs only; entities never leave the API.
  - For example, `UserDto` has no password hash.
  - Request DTOs are validated with Data Annotations.
- **Auth:**
  - The backend uses JWT Bearer authentication, and `[Authorize(Roles = "Admin")]` on the users endpoints.
  - In the frontend, an HTTP interceptor adds the token and handles 401. Route guards (`authGuard`, `adminGuard`) protect the pages.
- **Frontend:**
  - Angular 22 standalone components with signals.
  - Each page has its own store, provided at page level.
  - Components never call `HttpClient` directly.

The full architecture document is [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (in Hebrew). The API requests, ready to run top to bottom, are in [backend/Dashop.Api/Dashop.Api.http](backend/Dashop.Api/Dashop.Api.http).

## By design / known limitations

The project only builds the screens that have a design. These parts are shown as in the design but do nothing on purpose:

- **Top bar:** the language button ("English"). Switching language is out of scope.
- **Stations table:** the row chevron (expand) and the "…" row menu.
- **Users table:** the Roles and Segments "View" buttons.
- **Stub pages:** Home, Tasks, and the Admin settings sections other than Users (Preferences, Roles, Maintenance, ForeScout, Policies, Segments, KeyCloak, Cache, Logs). They show "This page is not built yet."
- **Message board:**
  - It shows the seeded sample messages and is read-only. No action writes new messages.
  - The Advanced tab shows "No messages".

## Tests

The automated tests are kept on the developer's machine and are not part of the submitted repository. If you have them locally, run:

```
dotnet test backend/Dashop.Api.Tests/Dashop.Api.Tests.csproj
cd frontend
npm test
```

Without the tests, check the project by hand with `Dashop.Api.http` (backend) and the steps in [Run it](#run-it) (frontend).
