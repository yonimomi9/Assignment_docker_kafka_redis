# Work plan

Nine stages. Each stage is a vertical slice (backend + frontend together) that ends with something the user can run and check. Follow the working rules in `CLAUDE.md`: one stage at a time, explain in simple English first, verify for real, wait for approval.

Overview:

| Stage | What | Result |
|---|---|---|
| 0 | Setup | Both projects run and talk to each other |
| 1 | Login | Real login against the server |
| 2 | Shell | Sidebar, top bar, protected routes, Log out |
| 3 | Stations: Blocked | List, search, sort, select, release |
| 4 | Stations: Released | Countdown, renew, automatic re-block |
| 5 | Users: list | Table, search, sort, paging, View |
| 6 | Users: actions | Add, Edit, Remove |
| 7 | Message board | Real messages written by real actions |
| 8 | Final review (done) | Audit, layout polish, README, cleanup, tests kept local only. The project is complete |

Scope rules (`CLAUDE.md`, rules 10 and 11): only screens with a design in `docs/design/` are built, and logic comes before polish. Parts without a design are marked **out of scope: no design** below.

Every stage ends with: files list, how to verify (CLI and visual), a responsive check at 1440, 768 and 360 only, and a question whether to continue.

---

## Stage 0: Setup

**Goal:** both sides run, and the browser can reach the API through the proxy.

Backend
- Inspect the current repo first. Arrange it into `backend/Dashop.Api` and `frontend` as in `CLAUDE.md`. Ask before moving or deleting anything that is not a template file.
- Remove the template code (WeatherForecast). Fix the URL to `http://localhost:5080`.
- Add packages: `Microsoft.AspNetCore.Authentication.JwtBearer`, `BCrypt.Net-Next`.
- Create the folder skeleton (Controllers, Services, Repositories, Models, Dtos, Infrastructure, Middleware, Extensions, Data).
- Add `JsonFileStore<T>` (lock, atomic write), `DataOptions` (Data path), `TimeProvider` registration, `ExceptionHandlingMiddleware`, and `ServiceCollectionExtensions`.
- Add a temporary `GET /api/health` returning `{ "status": "ok" }`. (Removed in Stage 8.)
- Enable the built-in OpenAPI document (`/openapi/v1.json`) in Development.
- Add `Dashop.Api.http` with the health request (for the VS Code REST Client extension).

Frontend
- Remove the template content. Add `proxy.conf.json` (`/api` -> `http://localhost:5080`).
- Install `@fontsource/rubik`. Create `styles/tokens.css` and `base.css` (colors, fonts, spacing from the design; ask the user for Figma CSS if exact values are needed).
- A temporary page that calls `/api/health` and shows the result.
- Add `.gitignore` entries (bin, obj, node_modules, dist, `Data/*.json` is NOT ignored for now).

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: `dotnet build ../Dashop.slnx`, then `dotnet run` (from `backend/Dashop.Api`), then `curl http://localhost:5080/api/health` returns `{"status":"ok"}`.
- Visual: `npm start` (same as `ng serve --proxy-config proxy.conf.json`), open `http://localhost:4200`, the page shows the health result coming from the server.

---

## Stage 1: Login

**Goal:** real authentication. Design: `docs/design/01-login.png`.

Backend
- Models/Dtos: `User`, `LoginRequest`, `LoginResponse`, `UserDto`.
- `IUserRepository` + `JsonUserRepository`. `IPasswordHasher` + `PasswordHasher` (BCrypt). `ITokenService` + `TokenService` (JWT, 60 minutes, claims: id, username, email, roles). `IAuthService` + `AuthService`.
- `JwtOptions` in `appsettings.json` (dev key only). Add `AddJwtAuth` and call it.
- Users seeder: if `users.json` is missing, create 8 users (one Admin with the email in `CLAUDE.md`, one Operator, six more) with hashed passwords.
- `AuthController`: `POST /api/auth/login`. Wrong email or password returns 401 with one generic message.
- Add the login request to the `.http` file.

Frontend
- `core/auth`: `AuthService` (login, logout, `currentUser` signal, restore from storage), `TokenStorageService`, `authInterceptor` (adds token, on 401 go to `/login`), `authGuard`.
- `features/login/login.page`: matches the design (left form, right artwork). Reactive form, required fields and valid email, error message, disabled button while loading. Contact Us is a `mailto:` link.
- Routes: `/login`, and a temporary protected landing page that shows the logged-in user.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: login with the correct credentials returns a token; a wrong password returns 401; a protected call without a token returns 401.
- Visual: compare with `01-login.png`. Correct login enters the app, wrong shows the error, a refresh keeps you logged in, opening a protected URL while logged out goes to `/login`.

---

## Stage 2: Shell

**Goal:** the frame around every logged-in screen. Designs: `02-stations-blocked.png`, `04-admin-users.png`.

Backend: nothing new.

Frontend
- `layout/shell` with `sidebar` (logo, Home, Stations, Tasks, Admin settings), `topbar` (avatar, full name, role, Language button, Hide board button) and a content area with `router-outlet`.
- Message board panel container on the right, toggled by Hide board (empty for now).
- `shared/ui/page-header` (title + breadcrumb).
- Log out (clears token, goes to `/login`). The Admin settings icon is shown only to Admin users, protected by `adminGuard`.
- Routes per `CLAUDE.md`. Pages that do not exist yet point to a temporary stub.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- Visual: compare the frame with the two designs. Log in as Admin (Admin icon visible) and as Operator (hidden). Log out works. Typing `/admin/users` as Operator redirects away.

---

## Stage 3: Stations, Blocked tab

**Goal:** the first real data screen. Design: `02-stations-blocked.png`.

Order of work inside Stage 3 (one sub-part at a time, each approved before coding)
- 3a to 3e (done): backend list, `station.model`, `StationsService`, `StationsStore`, table and tabs.
- 3f-1 Search (server side: `search` through controller, service and the `Station.Matches` rule).
- 3f-2 Sorting (`sortBy`, `sortDir`, same server-side flow, sortable headers).
- 3g-1 Release, backend (`POST /api/stations/release`, `ReleaseRequest`, service rule, `Station.Release`, tests).
- 3g-2 Release, frontend (release bar placed simply under the table inside the card, no pinned footer).
- 3f-3 Refresh control (interval dropdown + Refresh button).
- 3f-4 Customize Columns (client only, saved in localStorage).
- The card layout work is postponed to Stage 8 ("Layout polish" below). Do not change the shell before then.

Backend
- `Station`, `StationDto`, `ReleaseRequest`, enums. Entity methods `Release`, `Block`, `IsReleaseExpired`.
- `IStationRepository` + `JsonStationRepository`, `IStationService` + `StationService`, `StationsController`.
- Stations seeder: about 25 stations (mix of Blocked and Released, some with Hebrew "switchDetails" text, reasons like New Device / Fingerprint Failure / Dot1X Auth Failed, block types acl / Port Block).
- `GET /api/stations` with `status`, `search`, `sortBy`, `sortDir`. `POST /api/stations/release`.

Frontend
- `features/stations`: `stations.page` (tabs Blocked / Temporary released, routes `/stations/blocked` and `/stations/released`), `stations.service`, `stations.store`, `station.model`.
- Components: `stations-table` (checkbox, expandable row, sortable headers, row `...` menu), `column-picker` (Customize Columns, saved in localStorage), `release-bar` ("Release stations for 10 Hours / 1 hour", disabled without a selection), `refresh-control` (interval dropdown + Refresh button).
- `shared/ui`: `tabs`, `search-input`.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: list Blocked; release two ids for 1 hour; the same stations now appear with `status=Released`.
- Visual: compare with the design. Search and sorting work, selecting rows enables the release buttons, releasing removes the rows from Blocked, the Refresh interval re-fetches.

---

## Stage 4: Stations, Released tab

**Goal:** the countdown and the automatic re-block. Design: `03-stations-released.png`.

Parts
- 4a (done): release means "exactly this long from now", so a release also renews.
- 4b (done): countdown pipe and one shared one-second clock.
- 4c (done): the store refreshes when the earliest release ends.
- 4d (done): the release bar on the Released tab.
- 4e (done, shrunk by Rule 2): final checks, only these two:
  - Backend check: release a station for 1 hour, edit `releasedUntil` in `stations.json` to a past time, call `GET /api/stations`, and the station is Blocked.
  - Final test runs: `dotnet test ../Dashop.slnx` and `ng test`, plus both builds.
  - Dropped: 1920 / 1024 / 480 widths and the 200% zoom check.

---

## Stage 5: Users, list

**Goal:** Admin settings with the users table. Design: `04-admin-users.png`.

Roles: only **Admin** and **Operator** exist. **No Viewer** (decision: it is not in the designs, Rule 1).

Order of work inside Stage 5 (one part at a time, logic first)
- **5a (done) Roles on the server:** `Roles` constants (`Roles.Admin`, `Roles.Operator`) used by the seeder; a 403 handler (`ProblemDetailsAuthorizationHandler`) so a failed role check returns ProblemDetails; one `isAdmin` helper in the frontend (`core/auth/roles.ts`) used by `adminGuard` and the sidebar. A test-project-only endpoint checks the 403 shape with the real pipeline.
- **5b (done) Users list, backend logic:** `IUserRepository.GetAllAsync`, `User.Matches`, `UserSortOptions`, `PagedResult<T>`, `IUserService` + `UserService` (search, sort, paging), tests.
- **5c (done) Users endpoint:** `GET /api/users` with `[Authorize(Roles = Roles.Admin)]`, query validation (400), `.http` requests, and the Operator-gets-403 test. Integration tests run the real app with `WebApplicationFactory<Program>` and a temp data folder.
- **5d (done) Users store and service (frontend logic):** `user.model`, `users.service`, `users.store` (signals, search, sort, page, cancel older request), shown as a bare list on `/admin/users`.
- Admin sub-menu icons added (`admin-sidebar-icons/*.svg`, mask classes `icon-admin-*` in `styles/icons.css`).
- **5e (done) Admin page and Users table (screen):** `admin.page` (title, breadcrumb, sub-menu, nested outlet) and `users.page` with search, sortable Username, View buttons.
- **5f (done) Page size and paging (screen):** the "Show" dropdown and Previous / Next.

Backend
- `UserDto`, `PagedResult<T>`. `IUserService` + `UserService` (list with search, sort, paging). `UsersController` (`[Authorize(Roles = Roles.Admin)]`), `GET /api/users`.

Frontend
- `features/admin/admin.page`: title, breadcrumb, the sub-menu (Preferences ... Logs) and a nested `router-outlet`. Only Users has a design (`04-admin-users.png`); the other sub-menu items stay the existing stubs.
- `features/admin/users`: `users.page`, `users.service`, `user.model`. Search and sortable Username (`04`), the "Show" page-size dropdown (only drawn in `05` and `06`), paging controls (no design for the control itself: keep it minimal, needed for the API's `page`/`pageSize`), the Roles and Segments View buttons shown as in `04`.
- **Out of scope: no design:** the popup that View would open. The buttons are shown but do nothing. Sorting by First name, Last name, Roles or Segments (only Username shows a sort arrow in the design).

Verify
- Verified at 1440, 768 and 360px wide (see "Responsive rules" in `CLAUDE.md`).
- CLI: as Admin the list returns `items` and `totalCount`; as Operator the same call returns 403 (ProblemDetails).
- Visual: compare with `04-admin-users.png`. Search, sort and page size work.

---

## Stage 6: Users, actions

**Goal:** Add, Edit, Remove. Designs: `05-edit-user.png`, `06-remove-user.png`.

Parts
- **6a (done) Backend:** `CreateUserRequest` / `UpdateUserRequest` (Data Annotations, `[AllowedRoles]`), `POST` (201 + Location, initial password from `Seed:InitialPassword`), `PUT` (404), `DELETE` (204). Unique username and email ignoring case (409). Cannot remove yourself, cannot remove or demote the last Admin (409). New id chosen inside the file lock. `NotFoundException` / `ConflictException` mapped to 404 / 409 ProblemDetails by `ExceptionHandlingMiddleware`. Roles are optional in the API (the dialog has no roles field): new users get Operator, an edit keeps the roles.
- **6b (done) Frontend:** the Add / Edit dialog (`user-form-dialog`) and the Remove dialog (`remove-user-dialog`), native `<dialog>` with `showModal()`, wired to the store (`createUser`, `updateUser`, `removeUser`, `saving`, `saveError`, `fieldErrors`). Both live in `features/admin/users/` (only one page uses them).

Backend
- `UserRequest` with validation. `POST`, `PUT`, `DELETE` in the service and controller. Unique email and username (409). Cannot delete the logged-in user. New users get the initial password from config (hashed).

Frontend
- `user-form.dialog` for Add and Edit (Username, First name, Last name, Email, Close, Save) using `shared/ui/dialog`.
- `shared/ui/confirm-dialog` for Remove (warning icon, Cancel / Remove).
- Refresh the table after each action. Show validation and server errors in the dialog.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: create, update, delete a user and see `users.json` change; a duplicate email returns 409.
- Visual: compare dialogs with the designs. Add, edit and remove all update the table and the file.

---

## Stage 7: Message board

**Goal:** the right-hand panel with real messages. Design: the Message board in `02`, `03` and `04` (tabs Messages / Advanced, icon per type, text, time, close button).

Decisions: 6 types, all seeded samples with no feature behind them: `StationReleased`, `StationsBlocked`, `User`, `Segment`, `Error`, `Success`. The seeder writes the 8 rows from the design board. The Advanced tab renders an empty state only. Any logged-in user reads all messages.

Parts
- **7a (done) Messages backend:** `Message`, `MessageType`, `MessageDto`, `IMessageRepository` + `JsonMessageRepository` (id inside the lock, newest 200 kept), `IMessageService` + `MessageService` (`WriteAsync` never throws), `MessagesController` (`GET /api/messages?limit=`, 1-100, default 50), `MessagesSeeder`.
- **7b (skipped on purpose):** no service writes messages. The messages are seeded samples and the board is read-only.
- **7c + 7d (done) Board, done together:** `layout/message-board/` has `message.model.ts`, `messages.service.ts` and `message-board.store.ts` (provided by the board). It loads `GET /api/messages` once each time the board opens, with no polling or timers. The board shows the Messages / Advanced tabs (Advanced = "No messages"), 42px colored icon tiles with 20px icons (`icon-message-*` cropped from the Figma tile exports, `icon-admin-segments` for segments) and `HH:mm` times.

**Stage 7 is done in this reduced form.** The Backend / Frontend / Verify notes below are the original plan, kept for reference.

Backend
- `Message`, `MessageDto`, `IMessageRepository` + JSON implementation, `IMessageService` + `MessageService`, `MessagesController` (`GET /api/messages?advanced=`).
- Messages seeder (8 messages like the design).
- `StationService` and `UserService` write a message after a release, add, edit or remove (for example "1 Station released").

Frontend
- `features/messages`: `message-board` (tabs Messages / Advanced, icon per type, text, time, close button), `messages.service`, `message.model`. It refreshes together with the page, and Hide board toggles it.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: perform a release, then `GET /api/messages` shows the new message first.
- Visual: do a release and a user edit in the UI, and the board shows the new entries after a refresh.

---

## Stage 8: Final review

**Goal:** a short, logic-focused finish. Under Rules 1 and 2 most of the old Stage 8 is dropped.

Kept
- Backend: review error responses (consistent ProblemDetails) and add a short `README.md` with run steps and demo credentials.
- Tests stay on the user's machine only and are not submitted (do this at the very end, not before): add the test project (`backend/Dashop.Api.Tests/`) and the frontend specs (`frontend/src/**/*.spec.ts`) to `.gitignore`, run `git rm -r --cached` on them, and remove the test project from `Dashop.slnx` so the solution still builds without it. Keep running the backend tests by project path: `dotnet test backend/Dashop.Api.Tests/Dashop.Api.Tests.csproj`.
- Loading, empty and error states only on the screens we built (Users table; Stations already has them).
- Full walkthrough in the order: login, stations, release, released tab, users add / edit / remove, message board, logout. Report anything that does not match the designs. Browser check at 1440 / 768 / 360 only.

Done (Stage 8 fixes)
- `HealthController` removed (temporary since Stage 0); nothing else used `/api/health`.
- `Dashop.Api.http` cleaned: grouped (Auth, Stations, Users, Messages, OpenAPI), numbered 1-47, runnable top to bottom.
- 12 unused images removed from `frontend/public/images` (`sidebar-icons/`, `adduser-button-icon.svg`, the uncropped `message-*.svg` exports).
- Root `.gitignore` rewritten for this project only (the Python template is gone).
- `docs/ARCHITECTURE.md`: messages are 6 seeded sample types, the board is read-only, `GET /api/messages?limit=`.
- Root `README.md` written (run steps, logins, data, architecture, by-design limits, tests); `frontend/README.md` points to it.
- **Tests removed from the repo (done, the last step):** `backend/Dashop.Api.Tests/` and `**/*.spec.ts` are in `.gitignore` and untracked with `git rm -r --cached` (still on disk); the test project is removed from `Dashop.slnx`. Run them locally by path: `dotnet test backend/Dashop.Api.Tests/Dashop.Api.Tests.csproj`, `npm test` in `frontend`.

**Stage 8 is done. The project is complete.**

Out of scope: no design (dropped)
- Basic pages for Home, Tasks and each Admin section: the existing stub pages stay as they are, nothing more is built.
- "Layout polish" (shared grid, board aligned with the card, sticky header and thin scrollbar, reserved footer, short-window behaviour): dropped. If one small fix is needed to make a built screen usable, it is done on its own and kept minimal.
- **Layout polish (done):** fixed shell on wide screens (901px+ wide and 601px+ tall); the Stations and Users cards fill the height and only the table scrolls (sticky header, shared thin blue `.scroll-blue` scrollbar); the release bar and pager stay visible; the board list scrolls inside; smaller screens use normal page flow with a sticky top bar.
- The menu-label typos are already fixed.
