# PRD-007 — API Quality and Verification

## Outcome

The complete CRUD API is demonstrably correct, maintainable, observable, and consistent without adding unrelated platform features.

## Scope

- Consistent ProblemDetails mapping.
- OpenAPI contracts for authentication and task endpoints.
- Structured request/error logging without passwords or bearer tokens.
- Health/readiness behavior already supported by the solution.
- Automated domain, application, persistence, and HTTP tests.
- One documented command to build, migrate, run, and test.

## Test matrix

- Authentication: registration, duplicate email, valid login, invalid login, missing/invalid token.
- Validation: empty/oversized title, oversized description, invalid status, invalid date and pagination.
- Ownership: every read/write operation attempts access to another user's task.
- CRUD lifecycle: create → retrieve → list → update → delete → not found.
- Persistence: unique email, required columns, ownership relationship, UTC timestamps.

## Acceptance criteria

- [ ] `dotnet build` succeeds with no new warnings.
- [ ] `dotnet test` succeeds deterministically.
- [ ] At least one end-to-end test proves the authenticated CRUD lifecycle.
- [ ] Architecture tests enforce dependency direction.
- [ ] API errors use one documented shape and correct `400/401/404/409` semantics.
- [ ] Logs contain no credentials or tokens.
- [ ] README documents assumptions, tradeoffs, database setup, and test execution.
- [ ] No unrequested mediator, repository, mapping, or validation framework is added merely because AI suggested it.

