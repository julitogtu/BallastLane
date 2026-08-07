# PRD-005 — Update a Task

## Outcome

An authenticated user can edit the details and status of a task they own.

## CQRS contract

- `UpdateTaskCommand(userId, taskId, title, description, status, dueDate)` → updated task representation.

## Domain rules

- Reuse the same title, description, status, and due-date invariants as creation.
- A task supports `Pending → InProgress → Completed`.
- `Pending → Completed` is permitted for simple tasks.
- Reopening `Completed → InProgress` is permitted and documented.
- Updating changes `updatedAt` but not `createdAt` or owner.

## API contract

- `PUT /api/tasks/{taskId}` with a complete editable representation.
- Success → `200 OK`.
- Missing or non-owned task → `404`.
- Invalid data or status → `400`.

## Acceptance criteria

- [ ] The route ID is authoritative and cannot conflict with a body ID.
- [ ] Ownership and immutable fields cannot be changed.
- [ ] Domain methods enforce state changes; handlers do not set entity properties freely.
- [ ] Tests cover each allowed transition, invalid status, unchanged timestamps, and cross-user access.

