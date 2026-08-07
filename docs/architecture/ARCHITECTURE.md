# BallastLane — Architecture Documentation (C4 Model)

**Last updated:** 2026-08-07 · **Scope:** the whole repository (backend API + Angular frontend) · **Status:** current with the code as of this date.

## 1. About this document

This document describes BallastLane's architecture using the [C4 model](https://c4model.com) — a small set of hierarchical diagrams (**C**ontext, **C**ontainer, **C**omponent, **C**ode) that each zoom in one level further, plus dynamic (runtime/sequence) views for key flows. Diagrams are written in [Mermaid](https://mermaid.js.org/syntax/c4.html) so they render directly on GitHub and in any Mermaid-aware viewer — no external tooling required.

| Level | Question it answers | Section |
|---|---|---|
| **1 — System Context** | Who uses this system, and what other systems does it talk to? | §2 |
| **2 — Container** | What are the deployable/runnable units, and how do they communicate? | §3 |
| **3 — Component** | Inside one container, what are the major building blocks? | §4 |
| **Dynamic** | For a specific use case, in what order do components collaborate? | §5 |
| **4 — Code** | Not diagrammed here (classes are simple enough to read directly); the domain model is summarized in §6 instead. | §6 |

Read this alongside the root [`README.md`](../../README.md) (setup/run commands, documented assumptions and tradeoffs) and [`CLAUDE.md`](../../CLAUDE.md) (conventions for extending the codebase). This document explains *what the system looks like and why*; the README explains *how to run it*.

---

## 2. Level 1 — System Context

BallastLane is a **self-contained task-management system**: one human actor, one system, **no external systems**. It does not call out to a third-party identity provider, email service, or any other API — authentication (JWT issuance/verification) and password hashing are both handled inside the system using framework primitives (ASP.NET Core Identity's `PasswordHasher<T>`, `JsonWebTokenHandler`).

```mermaid
C4Context
  title System Context — BallastLane Task Management

  Person(user, "Registered User", "Wants to register, log in, and manage their own tasks")

  System(ballastlane, "BallastLane Task Management System", "Lets a user register, authenticate, and perform CRUD on tasks they own")

  Rel(user, ballastlane, "Registers, logs in, creates/lists/deletes tasks", "HTTPS, via web browser")

  UpdateLayoutConfig($c4ShapeInRow="2", $c4BoundaryInRow="1")
```

**Key facts:**
- A single actor type: **Registered User**. There is no admin role, no multi-tenant organization concept, and no distinction between user types anywhere in the domain.
- A user can only ever see and act on **their own** tasks — enforced end-to-end, not just at the UI layer (see §8, "Ownership is never disclosed").
- No external systems are integrated. If a future requirement introduces one (e.g. email verification, an external IdP), it would be added here as a new `System_Ext` node.

---

## 3. Level 2 — Containers

```mermaid
C4Container
  title Container Diagram — BallastLane Task Management System

  Person(user, "Registered User")

  System_Boundary(ballastlane, "BallastLane Task Management System") {
    Container(spa, "Task Management Web App", "Angular 21, TypeScript, standalone components", "Registration/login forms, task grid, task creation form. Renders entirely in the browser.")
    Container(api, "BallastLane API", "ASP.NET Core 10 Minimal API", "JSON/HTTPS endpoints for auth and task CRUD. Validates input, enforces ownership, issues JWTs.")
    ContainerDb(db, "Task Database", "SQLite (ballastlane.db)", "Stores Users and Tasks. A single file on the API host's local disk.")
  }

  Rel(user, spa, "Uses", "HTTPS, browser")
  Rel(spa, api, "Calls /api/auth/*, /api/tasks/*", "JSON over HTTPS, JWT bearer token")
  Rel(api, db, "Reads/writes Users and Tasks", "EF Core (SQLite provider)")

  UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

| Container | Technology | Responsibility | Talks to |
|---|---|---|---|
| **Task Management Web App** | Angular 21 (standalone components, signals, Reactive Forms), Vitest, ESLint | Everything the user sees and interacts with: registration/login forms, the task grid, the task-creation form, session/token lifecycle in the browser. | `BallastLane API` over `/api/*` (JSON, JWT bearer in `Authorization` header) |
| **BallastLane API** | ASP.NET Core 10 Minimal APIs, Mediator (source-generated CQRS), FluentValidation, EF Core, `JsonWebTokenHandler` | Owns all business rules: registration/login, password hashing, JWT issuance and verification, task CRUD, ownership enforcement, validation, error shaping (`ProblemDetails`). | `Task Database` (EF Core / SQLite) |
| **Task Database** | SQLite, single file `ballastlane.db` | Durable storage for `Users` and `Tasks`. No separate database server or container — the file lives next to the running API process. | — |

**Why no separate "identity" or "auth" container:** authentication is a *feature* of the API (PRD-001), not a separate deployable service — there was no existing auth mechanism to integrate with, so the API issues and validates its own JWTs using framework primitives. This keeps the system to two runtime containers plus a database file, appropriate for the project's actual scale (see `CLAUDE.md`: "the team is solo... this project uses plain Clean Architecture... rather than full DDD").

**Communication contract:** the SPA never talks to the database directly, never embeds a server URL (`API_BASE_URL` is injected from `environment.ts`), and the API never serves HTML — it is a pure JSON API. In development the two containers run on different ports (`4200` and `5293`) and are bridged by the Angular dev-server proxy rather than CORS (see §7).

---

## 4. Level 3 — Components

### 4.1 BallastLane API

The API follows Clean Architecture: `Domain → Application → Infrastructure → Api`, dependencies point inward, and `Domain` has zero framework references. The component diagram below groups components by project/layer.

```mermaid
C4Component
  title Component Diagram — BallastLane API container

  Container_Boundary(api, "BallastLane.Api") {
    Component(pingEp, "Ping Endpoints", "Minimal API group (IEndpointGroup)", "GET /api/ping — liveness check, no auth")
    Component(authEp, "Auth Endpoints", "Minimal API group (IEndpointGroup)", "POST /api/auth/register, POST /api/auth/login — no auth required")
    Component(tasksEp, "Tasks Endpoints", "Minimal API group (IEndpointGroup), RequireAuthorization()", "GET/POST /api/tasks, GET/PUT/DELETE /api/tasks/{id}")
    Component(jwtMw, "JWT Bearer Authentication", "ASP.NET Core middleware", "Validates issuer, audience, signature, lifetime on every request")
    Component(currentUser, "CurrentUser", "ICurrentUser implementation", "Extracts the caller's user id from the JWT 'sub' claim")
    Component(exHandlers, "Exception Handlers", "IExceptionHandler implementations", "ValidationExceptionHandler, MalformedRequestExceptionHandler, TaskStatusTransitionExceptionHandler → RFC 9457 ProblemDetails")
  }

  Container_Boundary(app, "BallastLane.Application") {
    Component(mediator, "Mediator", "Mediator (source-generated)", "Dispatches each command/query to its single handler")
    Component(validationBehavior, "ValidationBehavior", "Pipeline behavior (generic over TMessage, TResponse)", "Runs FluentValidation validators before a handler executes; throws on failure")
    Component(userHandlers, "User Handlers", "RegisterUserHandler, LoginUserHandler", "Registration and login use cases")
    Component(taskHandlers, "Task Handlers", "Create/GetById/List/Update/DeleteTaskHandler", "Task CRUD use cases, always scoped to the caller's UserId")
  }

  Container_Boundary(infra, "BallastLane.Infrastructure") {
    Component(dbContext, "AppDbContext", "EF Core DbContext, implements IAppDbContext", "Users and Tasks DbSets, SQLite provider")
    Component(tokenService, "TokenService", "ITokenService", "Issues HMAC-SHA256-signed JWTs (1-hour lifetime)")
    Component(passwordHasher, "PasswordHasher", "IPasswordHasher, wraps ASP.NET Core Identity", "Hashes and verifies user passwords")
  }

  Container_Boundary(domain, "BallastLane.Domain") {
    Component(userEntity, "User", "Entity", "Email, PasswordHash, CreatedAtUtc — no framework dependency")
    Component(taskEntity, "TaskItem", "Entity", "Title, Description, Status, DueDateUtc — enforces its own status-transition rules")
  }

  ContainerDb(db, "Task Database", "SQLite")

  Rel(jwtMw, tasksEp, "Authorizes requests to")
  Rel(tasksEp, currentUser, "Reads UserId from")
  Rel(authEp, mediator, "Sends RegisterUserCommand / LoginUserCommand")
  Rel(tasksEp, mediator, "Sends Task commands/queries")
  Rel(mediator, validationBehavior, "Pipes every message through")
  Rel(validationBehavior, userHandlers, "Invokes (after validation passes)")
  Rel(validationBehavior, taskHandlers, "Invokes (after validation passes)")
  Rel(userHandlers, passwordHasher, "Hashes/verifies password via")
  Rel(userHandlers, tokenService, "Requests an access token from")
  Rel(userHandlers, dbContext, "Reads/writes")
  Rel(taskHandlers, dbContext, "Reads/writes")
  Rel(dbContext, userEntity, "Maps")
  Rel(dbContext, taskEntity, "Maps")
  Rel(dbContext, db, "SQL via EF Core")
  Rel(exHandlers, authEp, "Maps thrown exceptions for")
  Rel(exHandlers, tasksEp, "Maps thrown exceptions for")

  UpdateLayoutConfig($c4ShapeInRow="4", $c4BoundaryInRow="2")
```

| Component | Layer | Notes |
|---|---|---|
| `PingEndpoints`, `AuthEndpoints`, `TasksEndpoints` | Api | Each implements `IEndpointGroup` and is auto-discovered by `app.MapEndpoints()` via reflection — **`Program.cs` never changes when a new endpoint group is added**. `TasksEndpoints` applies `.RequireAuthorization()` once, to the whole group. |
| `CurrentUser` | Api | The *only* place a `UserId` is trusted from — always the JWT `sub` claim, never a client-supplied value in the URL or body. |
| Exception handlers | Api | Registered in a fixed order in `Program.cs`; combined with `app.UseStatusCodePages()` this guarantees every 400/401/404/409 response is a `ProblemDetails` body, including cases ASP.NET Core would otherwise leave empty. |
| `Mediator` + `ValidationBehavior<T>` | Application | Implements CQRS: one command/query type per use case, one handler each, cross-cutting validation runs uniformly through a pipeline behavior rather than being duplicated per-handler. |
| User/Task Handlers | Application | `internal sealed`, one per use case, depend only on `IAppDbContext`/`IPasswordHasher`/`ITokenService`/`ICurrentUser` abstractions — never on EF Core or ASP.NET Core types directly. |
| `AppDbContext` | Infrastructure | Implements `IAppDbContext` (declared in Application) against SQLite — the Application layer depends on an interface it owns, Infrastructure supplies the implementation (dependency inversion). |
| `TokenService`, `PasswordHasher` | Infrastructure | Thin wrappers over framework primitives (`JsonWebTokenHandler`, `Microsoft.AspNetCore.Identity.PasswordHasher<User>`) — no hand-rolled cryptography, per repository convention. |
| `User`, `TaskItem` | Domain | Zero project references. `TaskItem.UpdateDetails(...)` enforces the status state machine itself (throws `TaskStatusTransitionException`) — an invariant that lives in the entity, not scattered across handlers. |

### 4.2 Task Management Web App (Angular)

```mermaid
C4Component
  title Component Diagram — Task Management Web App container

  Container_Boundary(core, "core/") {
    Component(authService, "AuthService", "Injectable, signals", "login()/register()/logout(); persists {accessToken, expiresAtUtc, email} to sessionStorage")
    Component(authInterceptor, "authInterceptor", "HttpInterceptorFn", "Attaches Bearer token to API requests; on 401 logs out and redirects to /login")
    Component(authGuards, "Route Guards", "authGuard, anonymousGuard, homeRedirectGuard", "Protects /tasks; keeps authenticated users off /login and /register")
    Component(apiConfig, "API_BASE_URL", "InjectionToken", "Resolves the relative /api base URL from environment.ts / environment.prod.ts")
    Component(errorMapper, "mapApiError", "Pure function", "Normalizes ProblemDetails / ValidationProblemDetails into a typed ApiError")
    Component(utcDate, "parseUtcDate", "Pure function", "Appends 'Z' to offset-less backend timestamps before constructing a Date")
  }

  Container_Boundary(features, "features/") {
    Component(registerCmp, "Register", "Standalone component (lazy route)", "Registration form; reactive validation; redirects to /login on success")
    Component(loginCmp, "Login", "Standalone component (lazy route)", "Login form; redirects to returnUrl (default /tasks) on success")
    Component(taskService, "TaskService", "Injectable", "list()/create()/delete() — never sends a userId, the API derives ownership from the token")
    Component(taskList, "TaskList", "Standalone component (lazy route)", "Loads and renders the task grid; owns the delete-confirm flow")
    Component(taskCreate, "TaskCreate", "Standalone component", "Collapsible create-task form, nested inside TaskList")
  }

  Container_Boundary(shared, "shared/") {
    Component(header, "Header", "Standalone component", "Shows the signed-in user's email/avatar and a logout action")
    Component(toast, "ToastService / ToastContainer", "Signal-based service + component", "App-wide success/error notifications (e.g. 'Task created.', 'This task no longer exists.')")
    Component(pipes, "UtcDatePipe / StatusLabelPipe", "Pure pipes", "Display formatting for dates and task status values")
  }

  Container(api, "BallastLane API", "ASP.NET Core Minimal API")

  Rel(registerCmp, authService, "register()")
  Rel(loginCmp, authService, "login()")
  Rel(authGuards, authService, "Checks isAuthenticated()")
  Rel(authService, apiConfig, "Resolves base URL from")
  Rel(authService, api, "POST /api/auth/register, /api/auth/login", "JSON/HTTPS")
  Rel(taskList, taskService, "list(), delete()")
  Rel(taskCreate, taskService, "create()")
  Rel(taskService, api, "GET/POST/DELETE /api/tasks", "JSON/HTTPS, Bearer token")
  Rel(authInterceptor, api, "Attaches Authorization header to every request to")
  Rel(taskList, toast, "Shows success/error toasts via")
  Rel(taskCreate, toast, "Shows 'Task created.' via")
  Rel(taskList, header, "Rendered together on the /tasks route with")
  Rel(taskList, pipes, "Formats status and dates via")
  Rel(loginCmp, errorMapper, "Maps 401/validation errors via")
  Rel(registerCmp, errorMapper, "Maps validation errors via")
  Rel(taskList, utcDate, "Parses due/created/updated dates via")

  UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

| Component | Notes |
|---|---|
| `AuthService` | Single source of truth for session state — no other component reads/writes `sessionStorage` directly. Exposes `isAuthenticated`, `accessToken`, `email` as computed signals. |
| `authInterceptor` | Scoped by exact-prefix match against `API_BASE_URL`, never a substring match — so it can never accidentally attach the bearer token to a third-party request. |
| Route guards | `authGuard` (blocks anonymous access to `/tasks`), `anonymousGuard` (blocks authenticated users from `/login`/`/register`), `homeRedirectGuard` (routes `''`/`**`). |
| `TaskService` | Deliberately thin — three methods, no client-side filtering/pagination logic; the API is authoritative for what "my tasks" means. |
| `ToastService`/`ToastContainer` | Custom, signal-based — no external notification library, consistent with `CLAUDE.md`'s "Caching: None yet" / "Messaging: None yet" minimalism. |
| `parseUtcDate` | Exists specifically because SQLite round-trips strip the `Z` suffix from `DateTime` values, turning a UTC instant into what JavaScript would otherwise treat as local time — see §8. |

---

## 5. Dynamic views — key runtime flows

These show *one specific request* traced across containers and components — the C4 model's "Dynamic" diagram level, expressed here as sequence diagrams for maximum renderer compatibility.

### 5.1 Register → Login

```mermaid
sequenceDiagram
  actor U as User
  participant SPA as Task Management Web App
  participant API as BallastLane API
  participant App as Application (Mediator)
  participant DB as SQLite

  U->>SPA: Fill registration form, submit
  SPA->>API: POST /api/auth/register {email, password}
  API->>App: RegisterUserCommand
  App->>App: ValidationBehavior (FluentValidation)
  App->>DB: Check email uniqueness, insert User (hashed password)
  DB-->>App: OK
  App-->>API: Result&lt;RegisterUserResult&gt;
  API-->>SPA: 201 Created
  SPA-->>U: Toast "Account created." + redirect to /login (email prefilled)

  U->>SPA: Submit login form
  SPA->>API: POST /api/auth/login {email, password}
  API->>App: LoginUserCommand
  App->>DB: Look up User by normalized email
  DB-->>App: User row (or none)
  App->>App: Verify password hash; issue JWT (TokenService)
  App-->>API: Result&lt;LoginUserResult&gt; {accessToken, expiresAtUtc}
  API-->>SPA: 200 OK
  SPA->>SPA: AuthService stores {accessToken, expiresAtUtc, email} in sessionStorage
  SPA-->>U: Redirect to /tasks
```

Note: an unknown email and a wrong password for a known email return **the same** `401` status and body — the API never discloses which case occurred (see §8).

### 5.2 Create a task

```mermaid
sequenceDiagram
  actor U as User
  participant SPA as Task Management Web App
  participant API as BallastLane API
  participant App as Application (Mediator)
  participant DB as SQLite

  U->>SPA: Fill task form, submit
  SPA->>API: POST /api/tasks {title, description?, status?, dueDate?}<br/>Authorization: Bearer &lt;token&gt;
  API->>API: JWT middleware validates token
  API->>API: CurrentUser resolves UserId from 'sub' claim
  API->>App: CreateTaskCommand(UserId, title, ...)
  App->>App: ValidationBehavior (FluentValidation)
  App->>App: TaskItem.Create(...) — status defaults to Pending if omitted
  App->>DB: Insert Task row (UserId = caller's id)
  DB-->>App: OK
  App-->>API: Result&lt;CreateTaskResult&gt;
  API-->>SPA: 201 Created (TaskResponse)
  SPA->>SPA: TaskList prepends the new row (no reload)
  SPA-->>U: Toast "Task created."
```

### 5.3 Delete a task — stale-row (404) handling

```mermaid
sequenceDiagram
  actor U as User
  participant SPA as Task Management Web App
  participant API as BallastLane API
  participant App as Application (Mediator)
  participant DB as SQLite

  U->>SPA: Click Delete → Confirm
  SPA->>API: DELETE /api/tasks/{taskId}<br/>Authorization: Bearer &lt;token&gt;
  API->>App: DeleteTaskCommand(UserId, TaskId)
  App->>DB: Delete where Id = TaskId AND UserId = caller's UserId
  alt Task existed and was owned by caller
    DB-->>App: 1 row affected
    App-->>API: Result.Success()
    API-->>SPA: 204 No Content
    SPA-->>U: Row removed, toast "Task deleted."
  else Task did not exist, or belonged to another user
    DB-->>App: 0 rows affected
    App-->>API: Result.Failure() → mapped to NotFound
    API-->>SPA: 404 Not Found (ProblemDetails)
    SPA->>SPA: Row removed anyway (treat as already-gone)
    SPA-->>U: Toast "This task no longer exists."
  end
```

Note the deliberate symmetry with §8's ownership-hiding rule: a task owned by someone else produces the *same* `404` as a task that never existed — the frontend cannot distinguish "not found" from "not yours," by design.

---

## 6. Domain model

```mermaid
classDiagram
  class User {
    +Guid Id
    -string Email
    -string PasswordHash
    -DateTime CreatedAtUtc
    +Register(email, passwordHash, createdAtUtc) User$
    +NormalizeEmail(email) string$
  }

  class TaskItem {
    +Guid Id
    +Guid UserId
    +string Title
    +string? Description
    +TaskItemStatus Status
    +DateTime? DueDateUtc
    +DateTime CreatedAtUtc
    +DateTime UpdatedAtUtc
    +Create(userId, title, description, status, dueDateUtc, createdAtUtc) TaskItem$
    +UpdateDetails(title, description, status, dueDateUtc, updatedAtUtc)
  }

  class TaskItemStatus {
    <<enumeration>>
    Pending
    InProgress
    Completed
  }

  class TaskStatusTransitionException {
    +TaskItemStatus From
    +TaskItemStatus To
  }

  User "1" --> "*" TaskItem : owns (UserId FK, cascade delete)
  TaskItem --> TaskItemStatus : Status
  TaskItem ..> TaskStatusTransitionException : throws on illegal transition
```

Both entities inherit a shared `Entity` base (`Guid Id`) from `BallastLane.Domain.Common`. Neither entity — nor anything else in `BallastLane.Domain` — references EF Core, ASP.NET Core, or any other framework; the project has **zero** external project references, enforced by architecture tests (see PRD-007).

**Task status is a restricted state machine**, enforced inside `TaskItem.UpdateDetails(...)` itself (not in a handler or the API layer):

```mermaid
stateDiagram-v2
  [*] --> Pending
  Pending --> InProgress
  Pending --> Completed
  InProgress --> Completed
  Completed --> InProgress: reopen
  Pending --> Pending: no-op
  InProgress --> InProgress: no-op
  Completed --> Completed: no-op

  note right of Completed
    InProgress → Pending and
    Completed → Pending are
    rejected (400, TaskStatusTransitionException) —
    a deliberate, confirmed decision
    (see README §Assumptions)
  end note
```

---

## 7. Deployment

### 7.1 Local development (current, real topology)

This is how the system actually runs today — there is no deployed environment beyond a developer's machine.

```mermaid
C4Deployment
  title Deployment — local development

  Deployment_Node(machine, "Developer Workstation", "Windows / macOS / Linux") {
    Deployment_Node(browser, "Web Browser") {
      Container(spaRuntime, "Task Management Web App", "Compiled Angular JS/CSS", "Executes client-side")
    }
    Deployment_Node(vite, "Angular Dev Server", "Vite, listens on :4200") {
      Container(devProxy, "Dev Proxy", "proxy.conf.json", "Forwards /api/* to :5293 — avoids configuring CORS on the API")
    }
    Deployment_Node(kestrel, "Kestrel", ".NET 10, listens on :5293 (http profile)") {
      Container(apiRuntime, "BallastLane API", "ASP.NET Core Minimal API")
    }
    Deployment_Node(disk, "Local filesystem") {
      ContainerDb(dbFile, "ballastlane.db", "SQLite file, created/migrated automatically on API startup")
    }
  }

  Rel(spaRuntime, devProxy, "fetch('/api/...')")
  Rel(devProxy, apiRuntime, "Forwards", "HTTP")
  Rel(apiRuntime, dbFile, "Reads/writes", "EF Core")
```

**Why the dev proxy matters:** the API deliberately has **no CORS configuration** (confirmed — `Program.cs` registers no CORS services). The Angular dev server's proxy makes cross-origin requests unnecessary during development by forwarding same-relative-path requests server-side. `CLAUDE.md`/the frontend PRD explicitly forbid weakening backend CORS "to make development easier" — the proxy is the sanctioned alternative. One operational detail this surfaced: the backend's `https` launch profile enables `UseHttpsRedirection()`, which 307-redirects the proxy's plain-HTTP forwarded request and breaks it; local development should use the **`http`** launch profile (`dotnet run --project src/BallastLane.Api --launch-profile http`), which matches `proxy.conf.json`'s `http://localhost:5293` target.

### 7.2 Illustrative production topology (not yet implemented)

Nothing below is configured in this repository today — no Dockerfile, no CI/CD pipeline, no hosting config exist. This diagram exists only because `environment.prod.ts` already assumes same-origin deployment (`apiBaseUrl: '/api'`, relative) and it's useful to make that assumption's shape explicit for whoever implements it.

```mermaid
C4Deployment
  title Deployment — illustrative production topology (NOT YET IMPLEMENTED)

  Deployment_Node(edge, "Reverse Proxy / Static Host", "e.g. Nginx, or any static+reverse-proxy setup") {
    Container(staticSpa, "Task Management Web App", "Static build output (dist/TaskManagement.Web)", "Served as static files")
  }
  Deployment_Node(appHost, "Application Host", ".NET 10 runtime") {
    Container(apiProd, "BallastLane API", "ASP.NET Core Minimal API")
  }
  Deployment_Node(dbHost, "Persistent Volume") {
    ContainerDb(dbProd, "ballastlane.db", "SQLite file — would need a persistent volume/disk, or migrating to a server database, to survive redeploys")
  }

  Rel(staticSpa, edge, "Same origin, relative /api/* requests")
  Rel(edge, apiProd, "Reverse-proxies /api/* to", "HTTP")
  Rel(apiProd, dbProd, "Reads/writes")
```

If this is ever built, the same-origin assumption means **no frontend code changes** would be required (`apiBaseUrl` is already relative) — only reverse-proxy/hosting configuration.

---

## 8. Cross-cutting architectural decisions

These are decisions that shaped multiple components at once, not any single one. Each is already implemented and covered by an automated test; this table exists to make the *reasoning* discoverable without re-deriving it from the diff. (Full list, including narrower per-endpoint tradeoffs, is in the root README's "Assumptions and tradeoffs" section — this table only covers the ones with real architectural reach.)

| Decision | Rationale | Where enforced |
|---|---|---|
| **Ownership is never disclosed** — an unknown task id and another user's task both return `404`, never `403` | A `403` on a task id you don't own would confirm *that id exists*, leaking information about other users' data | `GetTaskByIdHandler`, `UpdateTaskHandler`, `DeleteTaskHandler` — all query scoped by `WHERE Id = @id AND UserId = @callerId` |
| **Login failure is indistinguishable** — unknown email vs. wrong password both return the same `401` body | Prevents user enumeration via the login endpoint | `LoginUserHandler`; verified by a test asserting byte-identical response bodies (`ProblemDetailsAssert.AssertEquivalentIgnoringTraceId`) |
| **CQRS via Mediator, one handler per use case** | Keeps each use case's business logic in exactly one place, testable in isolation from HTTP concerns | Every folder under `Application/{Users,Tasks}/*` |
| **Validation runs once, uniformly, via a pipeline behavior** | Avoids re-implementing "call the validator, check IsValid, map errors" in every handler | `ValidationBehavior<TMessage,TResponse>` |
| **Every error response is `ProblemDetails` (RFC 9457)**, even ones ASP.NET Core would otherwise leave bodyless (e.g. bare 404/401) | Consistent client-side error handling — the frontend's `mapApiError` can assume one shape everywhere | `IExceptionHandler` implementations + `app.UseStatusCodePages()` |
| **Domain has zero project references** | Business rules (e.g. the task status state machine) stay testable and reusable independent of EF Core/ASP.NET Core; enforced, not just aspirational | Architecture tests (PRD-007) |
| **JWT, not cookies; `sessionStorage`, not `localStorage`, on the frontend** | Stateless API scales without server-side session storage; `sessionStorage` limits token lifetime to the tab's life and avoids the wider XSS blast radius of `localStorage` persisting across browser restarts | `TokenService` (issuance), `AuthService` (client storage) |
| **The frontend never decodes the JWT** — token expiry uses only the server-returned `expiresAtUtc` | The backend remains the sole authority on token validity; the frontend's expiry check is advisory (UX only), not a security boundary | `AuthService.isUnexpired` |
| **`parseUtcDate` helper, never `new Date(rawApiString)` directly** | SQLite strips the `Z` suffix from round-tripped `DateTime` values (`Kind` becomes `Unspecified`) even though the value is always UTC; without this, every displayed timestamp would silently shift by the browser's local offset | `core/utc-date.ts`, used by every date-display path |
| **No CORS on the API; dev-server proxy instead** | Explicit instruction not to weaken backend security posture for developer convenience | `proxy.conf.json`, §7.1 |
| **Task status transitions are restricted**, not freely settable | `InProgress→Pending`/`Completed→Pending` were a genuine ambiguity in the source requirements, resolved by explicit stakeholder confirmation rather than silently assumed | `TaskItem.UpdateDetails` / `IsAllowedTransition` |
| **Hard delete only** — no soft-delete flag or recovery | Explicit scope decision for this exercise; a real product decision to revisit if "undo delete" becomes a requirement | `DeleteTaskHandler` |

---

## 9. Notation legend

| Symbol | Meaning |
|---|---|
| `Person` | A human actor |
| `System` | The system as a whole (Level 1 only) |
| `Container` | An independently deployable/runnable unit — an app, a server, a database (Level 2+) |
| `Component` | A cohesive unit of code inside one container — a class, module, or small group of them (Level 3) |
| `Rel` | A relationship, labeled with what crosses it and (where relevant) the protocol |
| Solid boundary box | A grouping — a system, container, or project, per the diagram's level |

---

## 10. Keeping this document current

Update this file when:
- A new `IEndpointGroup` is added → update §4.1's diagram/table and, if it introduces a new use case, §4.1 and §6.
- A new entity or enum is added to `BallastLane.Domain` → update §6.
- A new Angular feature or shared service is added → update §4.2.
- A cross-cutting decision is made (the kind that would otherwise only live in a PR description or a memory) → add a row to §8.
- Deployment is actually implemented → replace §7.2 with the real topology and remove the "NOT YET IMPLEMENTED" caveat.

This document is not generated — it is hand-maintained Markdown + Mermaid, kept in sync the same way code comments are: as part of the change that makes them true.
