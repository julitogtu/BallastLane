# PRD-001 — User Registration and Login

## Outcome

A person can create an account, authenticate, and receive credentials that identify them as the owner of subsequent task operations.

## Scope

### In scope

- Register a user with email and password.
- Log in with valid credentials.
- Persist the user without storing a plaintext password.
- Return a bearer token, or the repository's already-selected equivalent.
- Protect `/api/tasks` endpoints.

### Out of scope

- Password reset, MFA, email verification, social login, roles, and refresh-token rotation.

## CQRS contracts

- `RegisterUserCommand(email, password)` → user identifier and email.
- `LoginUserCommand(email, password)` → access token and expiration.

## Domain rules

- Email is required, normalized consistently, syntactically valid, and unique case-insensitively.
- Password is required and follows one documented minimum-strength rule.
- Password hashing uses ASP.NET Core Identity's hasher or another established library.
- Tokens contain a stable user identifier; secrets are configuration, never source code.

## API contract

- `POST /api/auth/register` → `201 Created`; duplicate email → `409 Conflict`; invalid input → `400`.
- `POST /api/auth/login` → `200 OK`; invalid credentials → `401 Unauthorized` with no indication of whether the email exists.

## Acceptance criteria

- [ ] Registration persists one normalized user and never stores/logs the plaintext password.
- [ ] Duplicate normalized emails are rejected at both application and database levels.
- [ ] Valid login returns an expiring credential containing the stable user ID.
- [ ] Invalid credentials produce the same public response for unknown email and wrong password.
- [ ] An unauthenticated request to `/api/tasks` returns `401`.
- [ ] Unit tests are written before handler implementation; integration tests cover both endpoints and the uniqueness constraint.

