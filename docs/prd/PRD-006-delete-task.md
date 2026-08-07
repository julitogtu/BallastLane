# PRD-006 — Delete a Task

## Outcome

An authenticated user can permanently remove a task they own.

## CQRS contract

- `DeleteTaskCommand(userId, taskId)` → success or not-found result.

## API contract

- `DELETE /api/tasks/{taskId}`
- Owned task → `204 No Content`.
- Missing or non-owned task → `404`.
- Repeating a successful delete → `404`.

## Acceptance criteria

- [ ] The delete operation is constrained by task ID and authenticated owner.
- [ ] No response body is returned with `204`.
- [ ] After deletion, get and list queries cannot return the task.
- [ ] Tests cover success, unknown ID, cross-user attempt, and repeated delete.

## Explicit tradeoff

Hard deletion is selected to keep the exercise focused. Audit retention, recovery, soft-delete query filters, and legal retention are deferred and must not be silently introduced by generated code.

