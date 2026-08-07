# PRD-003 — Retrieve a Task

## Outcome

An authenticated user can retrieve one task they own without learning whether another user's task exists.

## CQRS contract

- `GetTaskByIdQuery(userId, taskId)` → task representation or not-found result.
- The query is read-only and must not attach or mutate an entity.

## API contract

- `GET /api/tasks/{taskId}`
- Owned task → `200 OK`.
- Missing or non-owned task → `404 Not Found` using the same response shape.
- Malformed identifier → `400`.

## Acceptance criteria

- [ ] Ownership is part of the persistence query, not a controller-side check after unrestricted loading.
- [ ] Another user's task returns the same `404` behavior as an unknown ID.
- [ ] The response contains `id`, `title`, `description`, `status`, `dueDate`, `createdAt`, and `updatedAt`.
- [ ] The query performs no write and is covered by positive, missing, and cross-user tests.

