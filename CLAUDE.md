# DASHOP – working rules

Course project: a NAC-style admin dashboard. The goal is a correct fullstack structure (layers, OOP, DI, real client-server flow), not real NAC logic. All stages in `docs/PLAN.md` are done. How to run and the logins: `README.md`. Layers, auth and the API: `docs/ARCHITECTURE.md`. Designs: `docs/design/*.png` (ask the user for Figma CSS instead of guessing exact values).

Stack: .NET 10 Web API (Controllers, JWT, BCrypt, OpenAPI), Angular 22 (standalone, signals, Reactive Forms, plain CSS tokens, Rubik), JSON files in `backend/Dashop.Api/Data/`. No database, no Docker, no UI library, no NgRx.

## Backend rules
- Controller -> Service -> Repository -> `JsonFileStore<T>`; each layer depends only on the interface below it.
- Controllers: HTTP only, return DTOs. Entities never leave the API, hold their own rules, private setters.
- Constructor injection only; registration in `Extensions/ServiceCollectionExtensions.cs`. Singletons: `TimeProvider`, stores, repositories, hasher, token service. Services: Scoped.
- Errors: `ExceptionHandlingMiddleware` returns ProblemDetails; validation with Data Annotations. JSON is camelCase.
- Expired releases go back to Blocked on `GET /api/stations` (no background service). The message board is read-only (seeded samples).

## Frontend rules
- Component -> Store (signals, page-level) -> Service (HttpClient) -> API. Components never call HttpClient.
- Pages are `*.page.ts`, one folder per screen under `features/`. `core/` = auth, `layout/` = shell, `shared/` = reused UI.
- Three files per component (`x.ts`, `x.html`, `x.css`) with `templateUrl` / `styleUrl`; never inline `template:` or `styles:`.
- Keep it simple: share code only once two places use it. Page CSS stays in the page; only global things live in `styles/`.

## Responsive rules
- Usable from 360px up and at 150-200% zoom; no horizontal page scroll. Use flex/grid, `clamp()`, `min-height`, never Figma absolute sizes for layout. Keep Figma tokens (type, colors, spacing, radius).
- Breakpoints 1200 / 900 / 600 live in `frontend/src/styles/breakpoints.css`; media queries repeat those numbers.
- Never hide functionality: menus become drawers, toolbars wrap, tables scroll inside their card. Dialogs fit the viewport. Touch targets >= 40px on small screens.

## How we work
1. One task at a time; never start the next without the user saying so.
2. Before coding, explain in a few plain sentences what and why.
3. Keep to the task: no extra features or refactors; ask before changing the architecture.
4. After coding: files changed (one line each), how to verify (CLI and visual), and real results from running it yourself.
5. Propose a commit message; only commit when the user asks.
6. Structure over pixels: a reasonable design match is enough. Only build screens that have a design (01-06); stub pages stay stubs.
7. No new automated tests. Tests are local only (git-ignored, not in `Dashop.slnx`); if they exist locally and break, fix them. No real-browser pass unless asked; then check 1440 / 768 / 360.
8. Code, identifiers, comments and commits in English. Explain in simple, short English; never write Hebrew in chat (the terminal cannot render it).
