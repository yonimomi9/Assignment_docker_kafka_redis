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
| 8 | Basic pages and polish | Every menu item opens something, full walkthrough |

Every stage ends with: files list, how to verify (CLI and visual), the responsive check (see "Responsive rules" in `CLAUDE.md`), and a question whether to continue.

---

## Stage 0: Setup

**Goal:** both sides run, and the browser can reach the API through the proxy.

Backend
- Inspect the current repo first. Arrange it into `backend/Dashop.Api` and `frontend` as in `CLAUDE.md`. Ask before moving or deleting anything that is not a template file.
- Remove the template code (WeatherForecast). Fix the URL to `http://localhost:5080`.
- Add packages: `Microsoft.AspNetCore.Authentication.JwtBearer`, `BCrypt.Net-Next`.
- Create the folder skeleton (Controllers, Services, Repositories, Models, Dtos, Infrastructure, Middleware, Extensions, Data).
- Add `JsonFileStore<T>` (lock, atomic write), `DataOptions` (Data path), `TimeProvider` registration, `ExceptionHandlingMiddleware`, and `ServiceCollectionExtensions`.
- Add a temporary `GET /api/health` returning `{ "status": "ok" }`.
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

Backend
- Re-block expired releases inside the `GET /api/stations` flow (and save). Nothing else is new.

Frontend
- Released tab: extra column Release time with the countdown (`shared/pipes/countdown.pipe`, one shared timer). The same release buttons renew the period.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: release a station for 1 hour, edit `releasedUntil` in `stations.json` to a past time, call `GET` again, and it is Blocked.
- Visual: compare with the design. The countdown ticks every second; after it passes zero and the list refreshes, the station moves back to Blocked.

---

## Stage 5: Users, list

**Goal:** Admin settings with the users table. Design: `04-admin-users.png`.

Backend
- `UserDto`, `PagedResult<T>`. `IUserService` + `UserService` (list with search, sort, paging). `UsersController` (`[Authorize(Roles = "Admin")]`), `GET /api/users`.

Frontend
- `features/admin/admin.page`: title, breadcrumb, the sub-menu (Preferences ... Logs) and a nested `router-outlet`.
- `features/admin/users`: `users.page`, `users.service`, `user.model`. Search, sortable Username, "Show" page-size dropdown, paging controls, the Roles and Segments View buttons (open a small popup with the list from the user object).

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- CLI: as Admin the list returns `items` and `total`; as Operator the same call returns 403.
- Visual: compare with the design. Search, sort and page size work; View shows the lists.

---

## Stage 6: Users, actions

**Goal:** Add, Edit, Remove. Designs: `05-edit-user.png`, `06-remove-user.png`.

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

**Goal:** the right-hand panel with real messages. Design: any of the screenshots.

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

## Stage 8: Basic pages and polish

**Goal:** nothing leads to a dead end, then a full walkthrough.

Frontend
- Basic pages for Home, Tasks and each Admin section (built from `page-header` + `card`, static sample content).
- Loading, empty and error states on every screen. Fix the menu typos.
- Layout polish, done once for all screens (moved here from Stage 3; this touches the Stage 2 shell files):
  - The page content area and the Message board share a CSS grid in `shell.css`: two columns (content, board) and two rows (top block, main block), using subgrid so a page puts its title and tabs in row 1 and its card in row 2. The board is placed in column 2, row 2, so its top lines up with the card (as in `02-stations-blocked.png` and `04-admin-users.png`). When the board is hidden its column and gap disappear.
  - Files: `layout/shell/shell.css`, `layout/shell/shell.html` (at most a class that says whether the board column exists), `layout/message-board/message-board.css`, each page's own css, `features/stub/stub.page.css` only if the stub pages look wrong.
  - The card fills the remaining height. The rows scroll inside it with a thin blue scrollbar on the right (`scrollbar-width: thin`, `scrollbar-color` with the primary blue, plus the WebKit version), and the header row stays visible (`position: sticky; top: 0`, white background).
  - A reserved footer area at the bottom of the card (top border, `min-height` about 60px). Stage 3 (3g-2) puts the release bar under the table first, and here it moves into this footer.
  - Responsive: above 900px wide and tall enough, the shell is one screen high with no page scroll. At 900px and below (the board is already a drawer) the card has its natural height and the page scrolls normally. In short windows (for example 200% zoom) the card keeps a `min-height` and the page scrolls instead. Touch targets stay at 40px or more and nothing is hidden.
  - Check at 1440, 768, 360, 1920 and a short window (about 600px high), including `/home` and `/admin/users`.

Backend
- Review error responses (consistent ProblemDetails) and add a short `README.md` with run steps and demo credentials.

Verify
- Verified at 1920, 1440, 1024, 768, 480 and 360px wide, plus browser zoom 200% (see "Responsive rules" in `CLAUDE.md`).
- Full walkthrough in the order: login, stations, release, released tab, users add / edit / remove, message board, logout. Report anything that does not match the designs.
