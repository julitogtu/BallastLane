# BallastLane

A task-management application: an ASP.NET Core Minimal API backend (.NET 10, Clean Architecture — Domain → Application → Infrastructure → Api) and an Angular browser frontend.

## Architecture

See [`docs/architecture/ARCHITECTURE.md`](docs/architecture/ARCHITECTURE.md) for the full C4-model architecture documentation: system context, containers, components (backend and frontend), key runtime flows, the domain model, deployment topology, and the cross-cutting decisions behind them.

## Backend (ASP.NET Core API)

### One-time setup

Set the JWT signing key in user secrets (never committed to source):

```
dotnet user-secrets set "Jwt:Key" "<a long random string, 32+ bytes>" --project src/BallastLane.Api
```

### Build, migrate, run, test

```bash
# Build
dotnet build BallastLane.slnx

# Run — applies any pending EF Core migrations automatically on startup, then listens
dotnet run --project src/BallastLane.Api

# Test (unit, application, persistence, architecture, and HTTP integration tests)
dotnet test BallastLane.slnx

# Format check
dotnet format BallastLane.slnx --verify-no-changes
```

Migrations are applied automatically every time the app starts (`Database.Migrate()` in `Program.cs`), so no separate migrate step is required to run locally. To apply migrations without starting the app (e.g. in a script), run:

```bash
dotnet ef database update --project src/BallastLane.Infrastructure --startup-project src/BallastLane.Api
```

The API listens on `http://localhost:5293` by default (see `src/BallastLane.Api/Properties/launchSettings.json`) — this is the port the Angular dev-server proxy targets.

### Database

SQLite (`Microsoft.EntityFrameworkCore.Sqlite`). Connection string is `ConnectionStrings:DefaultConnection` in `src/BallastLane.Api/appsettings.json` (`Data Source=ballastlane.db`, created next to the running process). No external database server or container is required.

### API documentation

- Interactive UI (Development only): `/scalar/v1`
- Raw OpenAPI document (Development only): `/openapi/v1.json`
- Liveness check: `GET /api/ping`

### Authentication

`POST /api/auth/register` and `POST /api/auth/login` issue a JWT bearer token; all `/api/tasks` endpoints require `Authorization: Bearer <token>`.

## Frontend (Angular)

Location: `src/TaskManagement.Web`. Angular 21 (standalone components, strict TypeScript, Vitest).

### Prerequisites

- Node.js 20+ and npm.
- The backend API running separately (see above) — the frontend does not start or manage it.

### Setup and run

```bash
cd src/TaskManagement.Web

# Install dependencies
npm ci

# Start the dev server on http://localhost:4200 — proxies /api/* to the backend
# at http://localhost:5293 per proxy.conf.json, so no CORS configuration is needed
npm start
```

With both the backend (`dotnet run --project src/BallastLane.Api`) and the frontend (`npm start`) running, open `http://localhost:4200`.

### API base URL configuration

The API base URL is centralized in `src/environments/environment.ts` (dev) and `environment.prod.ts` (production build, swapped in via `fileReplacements` in `angular.json`). Both currently point to the relative path `/api` — in development this is resolved by the dev-server proxy (`proxy.conf.json`); in production it assumes the built app is served from the same origin as the API (a reverse proxy or single deployment unit). No component or service ever hard-codes a server URL.

### Tests, lint, production build

```bash
cd src/TaskManagement.Web

npm run lint          # ESLint (@angular-eslint)
npm test -- --watch=false   # Vitest — component, service, guard, and interceptor tests
npm run build          # production build to dist/TaskManagement.Web
```

### Manually verifying the full browser journey

1. Start the backend, then the frontend (see above).
2. Visit `http://localhost:4200` — redirects to `/login` when signed out.
3. Register a new account, confirm redirect to `/login` with the email prefilled and the password field empty.
4. Log in — confirm redirect to `/tasks` and the empty-state message.
5. Add a task — confirm it appears in the grid immediately, no page reload.
6. Click Delete, then Cancel — confirm the row remains and no request was sent (check the Network tab).
7. Click Delete, then Confirm — confirm the row is removed once the server responds.
8. Reload `/tasks` — confirm the session persists and the list reloads.
9. Click Log out, then try navigating directly to `/tasks` — confirm redirect to `/login?returnUrl=%2Ftasks`.

## Assumptions and tradeoffs

These were either explicitly stated by the PRDs or reasonably inferred where the PRDs left a detail open; each is covered by an automated test.

### Backend

- **Password strength**: minimum 8 characters (the PRD required "one documented minimum-strength rule" without specifying it).
- **Token lifetime**: 1 hour.
- **Login failure disclosure**: unknown email and wrong password return an identical `401` response (status and body), so a caller cannot distinguish which case occurred.
- **Task creation**: `status` defaults to `Pending` when omitted; `dueDate` must include an explicit UTC offset (e.g. `Z` or `+02:00`) — a bare local date/time is rejected as invalid, not silently assumed to be UTC.
- **Task retrieval/list ownership hiding**: an unknown task id and another user's task both return `404` (never `403`), so existence is never disclosed to a non-owner.
- **List response shape**: list items are a lighter "task summary" (no `description`) — the PRD's own CQRS contract calls these "summary results," distinct from the full representation returned by create/retrieve/update. Default page size is 20, maximum is 100. Default ordering: incomplete tasks first, then due date ascending (tasks with no due date sort last), then creation time descending.
- **Task update — status is required, not optional**: unlike create (where an omitted status defaults to `Pending`), update requires an explicit status on every request, since there is no sensible implicit default for an existing task's status.
- **Task update — status transitions are restricted**: `Pending→InProgress`, `InProgress→Completed`, `Pending→Completed`, and `Completed→InProgress` (reopening) are allowed; setting a task to its own current status is a no-op. `InProgress→Pending` and `Completed→Pending` are rejected with `400`. This was a genuine ambiguity in the PRD text, resolved by explicit confirmation before implementation rather than assumed.
- **Task update — route id is authoritative**: if a request body includes an `id` that conflicts with the id in the URL, the request is rejected with `400` rather than silently preferring one or the other.
- **Deletion**: hard delete only — no soft-delete flag, audit trail, or recovery, per the PRD's own explicit tradeoff.
- **Error response shape**: every `400/401/404/409` response is a single, consistent `ProblemDetails` (RFC 9457) body — including cases like "task not found" and "missing/invalid token" that ASP.NET Core would otherwise return with an empty body by default (`app.UseStatusCodePages()` closes that gap).
- **Request logging**: HTTP request/response properties and headers are logged; bodies are never logged (registration/login bodies carry the plaintext password), and the `Authorization` header is redacted by the framework's default header allow-list, so bearer tokens are never logged either.

### Frontend

- **Task grid "Description" column**: the backend's list endpoint (`GET /api/tasks`) returns a lighter `TaskSummaryResponse` that does not include `description` at all (only `id/title/status/dueDate/createdAt/updatedAt`) — confirmed by reading the actual backend contract, not assumed from the PRD's conceptual example. The grid keeps the Description column (required by the PRD's acceptance criteria) but always renders an em dash, since the field is never present in this endpoint's data.
- **Session persistence**: the access token and its expiration live in `sessionStorage` only (never `localStorage`), cleared on logout, expiration, or any backend `401`. `AuthService` is the single source of truth; no component reads or writes storage directly.
- **Token expiration**: uses the server-returned `expiresAtUtc` field only. The JWT itself is never decoded — the backend remains authoritative for authorization.
- **UTC timestamp parsing**: the backend serializes `DateTime` values without a `Z` suffix once they've round-tripped through SQLite (`Kind` becomes `Unspecified`), even though the value is always UTC. The frontend never passes a raw API timestamp straight to `new Date(...)`; a shared `parseUtcDate` helper appends `Z` when no offset is present before constructing a `Date`, so display formatting is never silently off by the browser's local timezone offset.
- **Due date input**: a plain `<input type="date">` (calendar date, no time-of-day) is converted to UTC midnight (`YYYY-MM-DDT00:00:00Z`) before being sent to the API, satisfying the offset requirement.
- **Delete confirmation**: implemented as an inline, keyboard-accessible confirm/cancel control in the row's Actions cell rather than a modal dialog — explicitly allowed by the PRD ("a simpler inline confirmation is acceptable") and avoids the focus-trapping complexity a modal would require.
- **No update/edit feature**: out of scope per the PRD; only create, list, and delete are implemented in the browser.
