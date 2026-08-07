# PRD-004 — List My Tasks

## Outcome

An authenticated user can see a useful, bounded list of their tasks.

## CQRS contract

- `ListMyTasksQuery(userId, status, dueBefore, page, pageSize)` → paged task summary results.

## Behavior

- Results are always restricted to the authenticated user.
- Optional filters: `status` and `dueBefore`.
- Default ordering: incomplete tasks first, then due date ascending with nulls last, then creation time descending.
- Default page size is 20; maximum is 100.
- Empty results return `200` with an empty `items` collection.

## API contract

- `GET /api/tasks?status=Pending&dueBefore=...&page=1&pageSize=20`
- Response includes `items`, `page`, `pageSize`, and `totalCount`.
- Invalid filters or pagination → `400`.

## Acceptance criteria

- [ ] No result from another user can appear.
- [ ] Filtering, ordering, empty results, and page boundaries are deterministic and tested.
- [ ] The data query projects directly to a read model and does not load unnecessary entity graphs.
- [ ] A database integration test proves ownership filtering.

