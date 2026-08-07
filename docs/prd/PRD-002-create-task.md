# PRD-002 — Create a Task

## Outcome

An authenticated user can record a task they own.

## CQRS contract

- `CreateTaskCommand(userId, title, description, status, dueDate)` → created task representation.
- `userId` is supplied by the authenticated request context, never by the JSON body.

## Domain rules

- `title` is required, trimmed, and limited to 200 characters.
- `description` is optional and limited to 2,000 characters.
- Omitted `status` defaults to `Pending`; supplied values must be supported.
- `dueDate` is optional, must include an offset, and is normalized to UTC.
- The aggregate creates its own ID and timestamps through testable abstractions.

## API contract

- `POST /api/tasks`
- Success: `201 Created`, task response, and `Location: /api/tasks/{id}`.
- Invalid request: `400 ValidationProblemDetails`.

## Acceptance criteria

- [ ] The authenticated user becomes the task owner regardless of client input.
- [ ] Valid minimum input creates a `Pending` task.
- [ ] All validation boundaries are automated.
- [ ] The response does not expose persistence-only fields.
- [ ] Creation is tested at domain, handler, and HTTP integration levels.

## AI implementation brief

Ask the AI to implement only this vertical slice, name the existing projects it must use, require tests first, prohibit architecture/scaffolding changes, and provide the exact request/response and validation rules above.

