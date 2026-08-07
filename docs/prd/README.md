# Task Management API — PRD Series

## Purpose

This backlog converts the take-home requirements into independently reviewable, value-producing increments for an existing .NET solution.

The sentence “Develop an ASP.NET Web API with endpoints that allow users to perform CRUD operations on the data” is interpreted as the **Generative AI task-management scenario**: tasks have a title, description, status, and due date, and belong to a user.

## Preconditions

- The .NET solution already exists.
- `CLAUDE.md` already defines repository-specific engineering instructions.
- Clean Architecture, DDD, CQRS, and TDD are the required implementation approach.
- These PRDs do not request solution scaffolding or creation of another AI-instruction file.

## Product decisions

- A user can access only their own tasks.
- Authentication uses the solution's existing mechanism. If none is implemented, PRD-001 supplies registration, login, and bearer-token authentication.
- Task status values are `Pending`, `InProgress`, and `Completed`.
- `dueDate` is an optional UTC timestamp. A past due date is allowed because the system must support overdue tasks.
- Deletes are hard deletes for this exercise.
- Commands change state; queries never change state.
- API DTOs do not expose domain entities or persistence models.

## Delivery order

| Order | PRD | Incremental value | Depends on |
|---:|---|---|---|
| 1 | PRD-001 User Registration and Login | Establishes an authenticated owner for task data | Existing solution |
| 2 | PRD-002 Create a Task | Delivers the first usable task workflow | PRD-001 |
| 3 | PRD-003 Retrieve a Task | Lets users view one owned task | PRD-002 |
| 4 | PRD-004 List My Tasks | Makes the system practically usable | PRD-002 |
| 5 | PRD-005 Update a Task | Supports editing and lifecycle progression | PRD-003 |
| 6 | PRD-006 Delete a Task | Completes task lifecycle management | PRD-003 |
| 7 | PRD-007 API Quality and Verification | Demonstrates production judgment and TDD evidence | PRD-001–006 |
| 8 | PRD-008 Generative AI Engineering Record | Demonstrates mature, auditable AI use | PRD-001–007 |

## Shared architecture guardrails

- **Domain:** entities, value objects, invariants, and domain errors; no ASP.NET Core, EF Core, or infrastructure references.
- **Application:** one command/query and handler per use case; interfaces for persistence, identity context, clock, and token generation.
- **Infrastructure:** EF Core mappings, repositories, migrations, password hashing, and token implementation.
- **API:** routes, authentication, request/response contracts, and standardized error mapping.
- Handlers must depend on abstractions and must not reference `DbContext` directly unless the repository's established conventions explicitly choose an application database abstraction.
- Controllers/endpoints must remain thin and contain no business rules.
- Use framework security primitives; do not generate custom cryptography.

## Shared HTTP conventions

- Base paths: `/api/auth` and `/api/tasks`.
- JSON uses camel case.
- Validation errors use RFC 9457-style `ProblemDetails`/`ValidationProblemDetails`.
- `401` means the caller is unauthenticated or has an invalid token.
- For an authenticated caller, an unknown task and another user's task both return `404` to avoid disclosing existence.
- All asynchronous operations propagate `CancellationToken`.
- Persistence timestamps are UTC.

