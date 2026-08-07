# BallastLane

A task-management REST API built with ASP.NET Core Minimal APIs on .NET 10, following Clean Architecture (Domain → Application → Infrastructure → Api).

## One-time setup

Set the JWT signing key in user secrets (never committed to source):

```
dotnet user-secrets set "Jwt:Key" "<a long random string, 32+ bytes>" --project src/BallastLane.Api
```

## Build, migrate, run, test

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

## Database

SQLite (`Microsoft.EntityFrameworkCore.Sqlite`). Connection string is `ConnectionStrings:DefaultConnection` in `src/BallastLane.Api/appsettings.json` (`Data Source=ballastlane.db`, created next to the running process). No external database server or container is required.

## API documentation

- Interactive UI (Development only): `/scalar/v1`
- Raw OpenAPI document (Development only): `/openapi/v1.json`
- Liveness check: `GET /api/ping`

## Authentication

`POST /api/auth/register` and `POST /api/auth/login` issue a JWT bearer token; all `/api/tasks` endpoints require `Authorization: Bearer <token>`.

## Assumptions and tradeoffs

These were either explicitly stated by the PRDs or reasonably inferred where the PRDs left a detail open; each is covered by an automated test.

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
