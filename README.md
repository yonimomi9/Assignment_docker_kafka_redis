# DASHOP

A fullstack course project: an admin dashboard in the style of a network access control system (ASP.NET Core 10 API + Angular 22).
All data is sample data in JSON files: there is no database and no real NAC logic ("Blocked" / "Released" is only a status field).

**Prerequisites:** .NET 10 SDK, Node.js 26 (npm 11).

**Run** (two terminals, from the repository root):

```
cd backend/Dashop.Api && dotnet run          # API on http://localhost:5080
cd frontend && npm install && npm start      # app on http://localhost:4200 (proxies /api to :5080)
```

**Logins:**

| Role | Email | Password |
|---|---|---|
| Admin | `israelisrael@gmail.com` | `Dashop123!` |
| Operator (no Admin settings) | `operator@dashop.local` | `Dashop123!` |

The JWT key and seed password in `appsettings.json` are for development only (override with `Jwt__Key`, `Seed__InitialPassword`).

**Reset the data:** stop the API, delete `backend/Dashop.Api/Data/*.json` and start it again; the seeders recreate the sample files.

**Not built on purpose:** the language button, the row chevron and "..." menu, the View buttons, the stub pages; the message board shows sample data.

**Tests** are kept locally only and are not part of the repository. `backend/Dashop.Api/Dashop.Api.http` has all API requests, runnable top to bottom.

Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
