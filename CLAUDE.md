# DASHOP – working rules

Course project: a NAC-style admin dashboard (a copy of Dashop). The goal is a correct fullstack structure (layers, OOP, DI, real client-server flow), not real NAC logic.

**Current work:** add Docker, Kafka and Redis (system notifications). The task: `docs/TASK.md`. How to run and the logins: `README.md`. Layers, auth and the API: `docs/ARCHITECTURE.md`. Designs: `docs/design/*.png` (ask the user for Figma CSS instead of guessing exact values).

Stack: .NET 10 Web API (Controllers, JWT, BCrypt, OpenAPI), Angular 22 (standalone, signals, Reactive Forms, plain CSS tokens, Rubik), MySQL with EF Core (`MySql.EntityFrameworkCore`). New: Docker Compose, Kafka (`Confluent.Kafka`), Redis (`StackExchange.Redis`). No UI library, no NgRx.

## Backend rules
- Controller -> Service -> Repository -> `DashopDbContext` (from a factory); each layer depends only on the interface below it.
- Controllers: HTTP only, return DTOs. Entities never leave the API, hold their own rules, private setters.
- Constructor injection only; registration in `Extensions/ServiceCollectionExtensions.cs`. Singletons: `TimeProvider`, context factory, repositories, seeders, hasher, token service. Services: Scoped.
- Errors: `ExceptionHandlingMiddleware` returns ProblemDetails; validation with Data Annotations. JSON is camelCase.
- Expired releases go back to Blocked on `GET /api/stations` (no background service for this; the Kafka consumer is the only BackgroundService). The message board screen is read-only; an Admin writes messages through the API only.
- Schema changes are EF migrations in `Infrastructure/Database/Migrations`, applied at startup.

## Frontend rules
- Component -> Store (signals, page-level) -> Service (HttpClient) -> API. Components never call HttpClient.
- Pages are `*.page.ts`, one folder per screen under `features/`. `core/` = auth, `layout/` = shell, `shared/` = reused UI.
- Three files per component (`x.ts`, `x.html`, `x.css`) with `templateUrl` / `styleUrl`; never inline `template:` or `styles:`.
- No shared abstractions, base classes or helpers before two places need them. Page CSS stays in the page; only global things live in `styles/`.
- Never draw assets (icons, images, SVG). Use existing ones or ask the user for them.

## Responsive rules
- Usable from 360px up and at 150-200% zoom; no horizontal page scroll. Use flex/grid, `clamp()`, `min-height`, never Figma absolute sizes for layout. Keep Figma tokens (type, colors, spacing, radius).
- Breakpoints 1200 / 900 / 600 live in `frontend/src/styles/breakpoints.css`; media queries repeat those numbers.
- Never hide functionality: menus become drawers, toolbars wrap, tables scroll inside their card. Dialogs fit the viewport. Touch targets >= 40px on small screens.

## Docker and config rules
- All addresses and secrets come from environment variables, never from code.
- Pin image versions (an exact tag, never `latest`).
- The user must be able to explain every line of the compose file and the Dockerfiles. Keep them short; no line without a reason.
- When something fails, read `docker compose logs` before asking the user anything.

## How to explain
The user has completed the Docker, Kafka and Redis courses. Do not teach the basics. Explain only what is specific to THIS project: why a line is here, what it connects to, what would break without it.

## How we work
The user is a student who wants to understand, check and see every step.

1. Work in small parts (1a, 1b, ...), one at a time. Never start the next part until the user says so.
2. Before each part, say in 2-3 plain sentences what we are about to build.
3. While coding, keep to the part: no extra features or refactors; ask before changing the architecture.
4. After coding: files changed, one line each. Then every new compose / Dockerfile / config line in the short form: what it does here, why, what breaks without it. For C#, explain the flow step by step, not boilerplate.
5. Connect each part to the oral questions in `docs/TASK.md`. Give the exact commands the user should run themselves to see the result.
6. Run it yourself first and report real results.
7. End with 3 short check questions; keep the answers hidden until the user asks.
8. Propose a commit message; only commit when the user asks.
9. Structure over pixels: a reasonable design match is enough.
10. Only build screens that have a design (01-06); stub pages stay stubs. **Exception:** the notifications screen is specified in text (`docs/TASK.md`), so build it with minimal styling.
11. Logic first: less effort on polish, more on structure and the client-server flow.
12. No new automated tests. Tests are local only (git-ignored, not in `Dashop.slnx`); if they exist locally and break, fix them. No real-browser pass unless asked; then check 1440 / 768 / 360.
13. Code, identifiers, comments and commits in English. Explain in simple, short English; never write Hebrew in chat (the terminal cannot render it).
14. Keep reports short and end each one with a "What to remember" section.
