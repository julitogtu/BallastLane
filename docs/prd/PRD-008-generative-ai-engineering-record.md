# PRD-008 — Generative AI Engineering Record

## Outcome

The submission proves that Generative AI accelerated the Task Management API while engineering judgment remained with the developer.

## Required record

For each implemented CRUD slice, capture:

1. The prompt or meaningful prompt excerpt.
2. The specific files or behavior AI proposed.
3. How the proposal was validated: compilation, tests, documentation, and manual review.
4. What was corrected, rejected, or rewritten and why.
5. The final evidence: passing test names or command output summary.

## Recommended prompt structure

Each prompt should state:

- Existing solution and `CLAUDE.md` must be followed.
- The single PRD being implemented.
- Allowed projects/files and forbidden scope expansion.
- CQRS command/query and ownership boundary.
- Domain invariants and exact HTTP behavior.
- TDD order: failing test, minimal implementation, refactor.
- Required validation and edge cases.
- A request for assumptions and tradeoffs, not hidden guesses.

## Mandatory human review gates

- Authentication and password handling use trusted framework APIs.
- User ID comes from authenticated context, never task payloads.
- Every query and mutation enforces ownership.
- Entity/domain models do not leak through HTTP contracts.
- Cancellation, async behavior, and UTC handling are correct.
- Generated tests contain meaningful assertions and fail when the behavior is broken.
- Database constraints agree with application rules.
- Dependencies comply with Clean Architecture.

## Examples of AI output to reject

- Plaintext or reversible password storage.
- Custom token signing or cryptographic primitives.
- A client-supplied `userId` used for authorization.
- A generic CRUD service that bypasses domain rules.
- Returning `403` only for another user's known task, thereby revealing its existence.
- In-memory-only tests presented as proof of database constraints.
- Unrequested frameworks or a rewrite of the existing solution.

## Acceptance criteria

- [ ] Every delivered slice has at least one recorded AI contribution or an explicit statement that AI was not used for it.
- [ ] At least three concrete corrections/rejections are documented.
- [ ] Security-sensitive suggestions identify the authoritative documentation or framework behavior used for verification.
- [ ] The record distinguishes AI-generated proposals from developer decisions.
- [ ] No secrets, complete bearer tokens, private data, or irrelevant conversation history are included.
- [ ] The final summary explains where AI should not be trusted without expert review.

