# DASHOP

Fullstack final project for a course. A network-access-control style admin dashboard: a login screen, a stations table (blocked / temporarily released devices), user administration and a message board.

The point of the project is a **correct fullstack structure** (layers, OOP, dependency injection, a real client-server integration). It is NOT to build real NAC logic. "Blocked" and "Released" are just a status field in a JSON file. All data is sample data.

## Read first

- `docs/PLAN.md` – the stages. **Work through them one at a time.**
- `docs/ARCHITECTURE.md` – the full architecture document (Hebrew). This file is the short version.
- `docs/design/*.png` – the Figma screens. The UI must match them. If you need exact values (colors, sizes, spacing), ask the user to paste the Figma CSS for that frame instead of guessing.

## Stack

- Backend: C#, ASP.NET Core Web API on .NET 10, Controllers, JWT Bearer auth, BCrypt.Net-Next, built-in OpenAPI.
- Frontend: Angular 22 (standalone components, signals, TypeScript), Angular Router, HttpClient, Reactive Forms, plain CSS with design tokens, Rubik font (`@fontsource/rubik`). No UI library, no NgRx.
- Data: JSON files in `backend/Dashop.Api/Data/`. **No database, no Docker.**
- Tooling: Node 26, npm 11, .NET SDK 10, Angular CLI 22.3.

## Repository layout

```
backend/
  Dashop.slnx
  Dashop.Api/
    Program.cs  appsettings.json
    Controllers/  Services/ (+Interfaces/)  Repositories/ (+Interfaces/)
    Models/  Dtos/  Infrastructure/ (+Options/)  Middleware/  Extensions/  Data/
  Dashop.Api.Tests/   (xUnit: entity rules, later service rules)
frontend/
  proxy.conf.json
  src/app/ core/  layout/  features/  shared/
docs/
```

The repo may currently contain only the default templates. Stage 0 inspects what exists and arranges it into this layout.

## Backend rules

- Layers: Controller -> Service -> Repository -> `JsonFileStore<T>`. A layer depends only on the **interface** of the layer below it.
- Controllers: HTTP only, no business logic, return DTOs. Entities never leave the API.
- Entities hold their own rules (`Station.Release(hours, now)`, `Station.Block()`, `Station.IsReleaseExpired(now)`), private setters.
- Constructor injection only. No static state, no `new` of services.
- Registration lives in `Extensions/ServiceCollectionExtensions.cs`, called from `Program.cs`.
- Lifetimes: `TimeProvider`, `JsonFileStore<T>`, repositories, `IPasswordHasher`, `ITokenService` = Singleton. Services = Scoped.
- `JsonFileStore<T>`: one instance per file, `SemaphoreSlim` lock, atomic write (temp file then replace).
- Errors: one `ExceptionHandlingMiddleware` returning RFC 7807 `ProblemDetails`. Validation with Data Annotations on DTOs.
- Messages: the board is read-only and shows seeded samples. `IMessageService.WriteAsync` exists (7a) but no service calls it (Stage 7 reduced on purpose).
- JSON is camelCase, same field names as the client models.
- Expired releases: on every `GET /api/stations`, a Released station whose `releasedUntil` has passed is set back to Blocked and saved. No background service.

## API

| Method | Route | Access | Notes |
|---|---|---|---|
| POST | /api/auth/login | public | `{email, password}` -> `{token, expiresAt, user}`; 401 on failure |
| GET | /api/stations | any user | `status` (Blocked/Released), `search`, `sortBy`, `sortDir` |
| POST | /api/stations/release | any user | `{ids, hours}` hours is 1 or 10; works on Blocked and Released (renews) |
| GET | /api/users | Admin | `search`, `sortBy`, `sortDir`, `page`, `pageSize` -> `{items, totalCount, page, pageSize}`; pageSize 10/25/50/100 (default 50); sortBy only `username` |
| POST | /api/users | Admin | `{username, firstName, lastName, email}`; initial password from config |
| PUT | /api/users/{id} | Admin | same fields; optional `roles` (Admin/Operator); 404 unknown id |
| DELETE | /api/users/{id} | Admin | 204; cannot delete yourself or the last Admin (409) |
| GET | /api/messages | any user | `limit` 1-100 (default 50), newest first -> `[{id, type, text, createdAt}]` |

Rules: email and username are unique (409 otherwise). All routes except login require a JWT (60 minutes).

## Data

- `users.json`: id, username, firstName, lastName, email, passwordHash, roles[], segments[]
- `stations.json`: id, mac, ip, switchDetails, operatingSystem, faculty, blockType, status (Blocked/Released), releasedUntil
- `messages.json`: id, type (StationReleased/StationsBlocked/User/Segment/Error/Success), text, createdAt (UTC). All 6 types are seeded samples (8 rows like the design); the seeder writes only when the file is missing. At most the newest 200 are kept.

Files are created from sample data on first run by a seeder (each stage seeds its own file). The `faculty` column keeps the name from the design and means the block reason.

## Frontend rules

- Flow: Component -> Store (signals) -> Service (HttpClient) -> API. Components never call HttpClient.
- Pages are standalone components named `*.page.ts` (`ng generate component ... --type=page`). One folder per screen under `features/`.
- `core/` = global singletons (auth). `shared/` = reusable UI (dialog, confirm-dialog, tabs, search-input, page-header, card, countdown pipe).
- **Three files per component**, same base name: `x.ts`, `x.html`, `x.css` (pages: `login.page.ts`, `login.page.html`, `login.page.css`). The decorator uses `templateUrl` and `styleUrl`. Never use inline `template:` or `styles:`, not even for small or temporary components.
- **Keep it simple:** no shared abstractions, base classes or generic helper components in advance. Share something only once two or more places already use the same code. Page-specific CSS stays in that page's `.css` file. Only truly global things (tokens, base styles, breakpoints) live in `styles/`.
- Page stores are provided at page level. Auth state is a root service with a `currentUser` signal.
- Routes: `/login` public; `/stations/blocked`, `/stations/released` need login; `/admin/users` and `/admin/:section` need login + Admin; `/home`, `/tasks` need login; everything else redirects to `/stations`.
- Dev: the Angular dev server proxies `/api` to `http://localhost:5080`, so no CORS.
- Customize Columns is client only (localStorage). The Stations list refreshes on the chosen interval; the Released countdown is computed in the client from `releasedUntil`.
- Pages with no Figma design (Home, Tasks, Admin: Preferences, Roles, Maintenance, ForeScout, Policies, Segments, KeyCloak, Cache, Logs) stay the simple stub pages that exist now. Do not build more (see rule 10).
- Fix the design typos in menu labels: "Cahce" -> "Cache", "KeyCloack" -> "KeyCloak".
- Language button is shown as in the design; switching language is out of scope.

## Responsive rules (apply to all frontend code)

The whole site must be responsive and scalable. If the window is shrunk or the browser is zoomed to 150-200%, the site stays fully usable: nothing functional is cut off, hidden or unreachable. Only purely decorative parts may be dropped on small screens.

- The Figma frames are desktop (1440 wide) reference only. Never copy Figma absolute positions or fixed pixel widths/heights for layout. Use flexbox/grid, percentages, `min-width`/`max-width`, `clamp()`, and `min-height` instead of `height`.
- Keep the Figma values for typography, colors, spacing and radius (the design tokens). They are the desktop look.
- No horizontal page scroll at any width from 360px up. Use `box-sizing: border-box` and let text wrap.
- Breakpoints (about 1200, 900, 600) live in one place: `frontend/src/styles/breakpoints.css`. CSS cannot use variables inside `@media`, so media queries repeat the same three numbers and must match that file.
- Functionality is never hidden. Menus and sidebars collapse into a toggle (hamburger/drawer), toolbars wrap, button groups stack. Only decorative parts (artwork, background images) may be hidden or shrunk. The brand logo always stays visible.
- Tables (Stations, Users): a container with horizontal scroll, or a stacked card layout on small screens. All columns, the search, the filters, "Customize columns" and the row actions (Add, Edit, Remove) stay reachable.
- Modals/dialogs: `max-width` with side margins, `max-height` with internal scroll, never larger than the viewport.
- Touch targets are at least 40px on small screens.
- Forms and inputs are `width: 100%` of their container, with a sensible `max-width`.
- When the user asks for a browser check, check at 1440, 768 and 360px wide and report what was seen. Nothing more is checked (rules 11 and 12); the layout rules above still apply when writing the CSS.

## How we work (important)

The user is a student who wants to **understand, check and see** every step. Rules:

1. **One stage at a time**, from `docs/PLAN.md`. Never start the next stage without the user saying so.
2. **Before coding**, explain in simple, short English, in a few plain sentences: what this stage builds and why. No jargon dumps, no long theory.
3. **While coding**, keep to the stage. No extra features, no refactors outside it. If the architecture needs to change, say so and ask first.
4. **After coding**, give a short summary in simple English: the files created or changed, one line each.
5. **Then show how to verify**, always both ways when possible:
   - CLI: the exact commands (`dotnet run`, `curl` or the `.http` file, `ng serve`) and what output to expect.
   - Visual: the URL to open and which `docs/design/*.png` to compare it against.
6. **Run it yourself** before saying a stage is done: build the backend, build the frontend, call the endpoints, and report real results. Do not claim it works without running it.
   A real-browser check is done only when the user asks for it (rule 12).
7. End with: what is done, what the user should check, and ask whether to continue to the next stage.
8. Propose a git commit message at the end of each stage. Only commit when the user asks.
9. **Priority: structure over pixels.** The goal is a correct fullstack structure and a real client-server integration (layers, DI, API, JSON data), not a pixel-perfect UI. Match the Figma screens reasonably (layout, colors, fonts, main spacing) with the values we already have. Do not measure PNGs element by element and do not fix small pixel differences. Spend the effort on the backend/frontend flow of each stage and on verifying it end to end. Keep the final report short: what was built, what to check, what is missing.
10. **Scope: only screens with a real design.** Implement only what has a design in `docs/design/*.png` (01-login to 06-remove-user). Screens, tabs, menu items or dialogs without a design there are NOT implemented. Keep the existing stub pages and sidebar items as they are, and build no more.
11. **Focus: logic first.** Spend less effort on design and frontend polish and more on logic, structure and the client-server flow. A reasonable match to the design is enough: no extra pixel work, no extra width checks beyond 1440 / 768 / 360, no new visual components unless the screen needs them.
12. **Tests: no new tests.** Automated tests are not needed for submission, so write NO new automated tests at all (not even short ones for risky rules). Existing tests stay and keep running (`dotnet test`, `ng test`) to catch regressions; if one fails because of a change, fix it. No "break the code on purpose" checks and no real-browser pass for every part, unless the user asks. Keep reports short. (Stage 8 removes the tests from the submitted repo; see `docs/PLAN.md`.)
13. Code, identifiers, commit messages and comments are in English. Explanations to the user are in simple, short English (the user's terminal cannot render Hebrew, so never write Hebrew in chat).

## Commands

```
# backend (http://localhost:5080)
cd backend/Dashop.Api
dotnet build ../Dashop.slnx
dotnet run
dotnet test ../Dashop.slnx   # backend tests (xUnit) in backend/Dashop.Api.Tests

# frontend (http://localhost:4200)
cd frontend
npm start   # runs: ng serve --proxy-config proxy.conf.json
```

## Demo credentials

Admin: `israelisrael@gmail.com` / `Dashop123!`. Operator: `operator@dashop.local` / `Dashop123!` (no access to Admin settings). Defined in `appsettings.json` (seed password) and the users seeder.

## Current stage

Stages 0 to 7 are finished (Stage 7 in a reduced form: the message board is read-only and shows seeded sample messages). Stage 8: the audit, layout polish and all review fixes (README, .http cleanup, health endpoint and unused images removed, .gitignore, ARCHITECTURE.md) are done. The only step left is removing the tests from the repo (see docs/PLAN.md, Stage 8), done last. Update this line when a stage is finished.
