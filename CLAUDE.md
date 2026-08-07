# BallastLane

REST API built with ASP.NET Core Minimal APIs on .NET 10.

## Architecture: Clean Architecture

Four-project layout with dependencies pointing inward. Domain has zero project references.

```
src/
  BallastLane.Domain/          # Entities, value objects, domain logic — no framework deps
  BallastLane.Application/     # Use cases (Mediator commands/queries), validators, IAppDbContext
  BallastLane.Infrastructure/  # EF Core (AppDbContext), external services — implements Application interfaces
  BallastLane.Api/             # Minimal API endpoints, Program.cs, auth
tests/
  BallastLane.Api.Tests/       # xUnit v3 + WebApplicationFactory<Program> integration tests
```

Domain complexity was assessed as rich, but the team is solo — per the architecture-advisor's
"team familiarity / right-size" guidance, this project uses plain Clean Architecture (entities,
no aggregates/value objects) rather than full DDD. If invariants across entity groups start
getting hard to enforce from Application handlers, revisit DDD + Clean Architecture (see the
`ddd` skill) — that's the intended evolution path, not a rewrite.

**Load skill:** `clean-architecture` when adding features here. `minimal-api` for endpoint patterns.

### Endpoint pattern (IEndpointGroup auto-discovery)

Every endpoint group implements `IEndpointGroup` (`src/BallastLane.Api/Extensions/IEndpointGroup.cs`)
and is auto-discovered by `app.MapEndpoints()` in Program.cs. **Program.cs never changes when you
add a new endpoint group** — just drop a new `IEndpointGroup` file in `Endpoints/`.
See `src/BallastLane.Api/Endpoints/PingEndpoints.cs` for the reference example.

### Data access

`IAppDbContext` (Application layer) is the persistence abstraction — prefer it over per-entity
repositories. `AppDbContext` (Infrastructure layer) implements it against SQLite. Add `DbSet<T>`
properties to both as entities are introduced; there are none yet since no feature has been
scaffolded.

## Tech Stack

| Concern | Choice |
|---|---|
| Database | SQLite (`Microsoft.EntityFrameworkCore.Sqlite`), connection string `DefaultConnection` in appsettings |
| Auth | JWT bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`). `Jwt:Issuer`/`Jwt:Audience` in appsettings.json; `Jwt:Key` is in **user secrets**, never commit it — see `authentication` skill for token generation (`TokenService` pattern using `JsonWebTokenHandler`) |
| Use cases | Mediator (source-generated, `Mediator.Abstractions`/`Mediator.SourceGenerator`) — one handler class per command/query |
| Validation | FluentValidation, registered via `AddValidatorsFromAssembly` in `BallastLane.Application/DependencyInjection.cs` |
| Caching | None yet — add HybridCache if a hot path needs it |
| Messaging | None yet — add Wolverine if async/event-driven workflows are needed |
| Testing | xUnit v3 + `WebApplicationFactory<Program>` for integration tests. No Testcontainers — SQLite doesn't need a container |
| Package management | Central (`Directory.Packages.props`) — never put a `Version` on a `PackageReference` in a `.csproj`, add the version to `Directory.Packages.props` instead |

## Conventions

- `.slnx` solution format, `src/` + `tests/` split, `Directory.Build.props` for shared MSBuild
  properties (`net10.0`, `Nullable enable`, `ImplicitUsings enable`).
- Handlers are `internal sealed class`, one per command/query, named `<Verb><Entity>Handler`.
- Endpoints return `TypedResults`, never bare `Results.Ok(...)` — see `minimal-api` skill for why.
- `Program.cs` exposes `public partial class Program;` at the bottom so
  `WebApplicationFactory<Program>` can see it from the test project.
- Secrets (JWT key, connection strings with credentials) go in user secrets locally, never in
  `appsettings.json`.

## Commands

```
dotnet build BallastLane.slnx
dotnet test BallastLane.slnx
dotnet run --project src/BallastLane.Api
```

## Related

- `/scaffold` — add a new feature slice (endpoint + handler + validator + DTOs)
- `/health-check` — assess project health
- `ddd` skill — evolution path if domain invariants outgrow plain Clean Architecture
