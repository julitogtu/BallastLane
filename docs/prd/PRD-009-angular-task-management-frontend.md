# PRD-009 — Angular Task Management Frontend

## Status

Ready for implementation

## Priority

P0 — Required browser experience for the implemented API

## Outcome

Create a new Angular application that provides a complete browser workflow for user registration, login, viewing the authenticated user's tasks, creating tasks, and deleting tasks through the existing ASP.NET Core endpoints.

After login, the application must navigate to the task page and load the user's tasks in a grid by default.

## Business value

The implemented backend becomes usable without Swagger, Postman, or direct HTTP calls. A user can create an account, authenticate, see their work immediately, add tasks, and remove tasks they no longer need.

## Dependencies

This PRD depends on the following backend increments being implemented and verified:

- PRD-001 — User Registration and Login.
- PRD-002 — Create a Task.
- PRD-004 — List My Tasks.
- PRD-006 — Delete a Task.
- The API-quality and error-contract behavior from PRD-007.

Before implementation, inspect the actual OpenAPI document or backend request/response contracts. The frontend must conform to the implemented contracts rather than guessing endpoint payloads.

## Assumptions

- The backend is available separately from the Angular development server.
- Authentication returns a bearer access token and its expiration. If the implemented API instead uses a secure cookie, adapt the transport while preserving all user-facing behavior in this PRD.
- Registration does not automatically authenticate the user unless the implemented API explicitly returns a valid authenticated session.
- The task-list endpoint returns only tasks owned by the authenticated user.
- No frontend task-update feature is required by this PRD.

## Scope

### In scope

- Create a new Angular application inside the existing repository.
- Configure routing and application bootstrap.
- Create a registration page.
- Create a login page.
- Maintain client-side authentication state.
- Protect the task route.
- Attach bearer credentials to API requests when required by the implemented backend contract.
- Load the authenticated user's tasks automatically after login and on direct navigation to the protected task route.
- Display the tasks in a responsive grid.
- Create a task.
- Delete a task after user confirmation.
- Display loading, empty, success, validation, and failure states.
- Add automated component, service, guard, and HTTP integration tests.
- Document local setup and execution.

### Out of scope

- Editing a task.
- Viewing a separate task-details page.
- Changing task status after creation.
- Password reset, email verification, MFA, social login, and refresh-token rotation.
- User administration or a user list.
- Pagination, sorting, and filtering controls unless already required by the implemented list endpoint for its default request.
- Server-side rendering.
- Offline mode.
- WebSockets or real-time synchronization.
- A third-party data-grid library.
- Changes to backend domain rules.
- Production hosting or deployment infrastructure.

## Technical direction

### Angular application

- Create the application in the repository location required by `CLAUDE.md`; if no location is defined, use `src/TaskManagement.Web`.
- Use the Angular version compatible with the repository's supported Node.js toolchain. For a fully new frontend with no repository constraint, use the current stable Angular release available in the environment.
- Prefer standalone components and the current Angular application configuration APIs.
- Use strict TypeScript settings.
- Use Angular Router.
- Use Reactive Forms.
- Use `HttpClient` with typed request and response contracts.
- Use a functional route guard and HTTP interceptor when supported by the selected Angular version.
- Use Angular's built-in state primitives and RxJS where appropriate; do not add a global state-management library for this scope.
- Use plain Angular templates and CSS for the task grid. Do not add AG Grid, Material Table, Bootstrap, or another UI framework unless it is already a repository standard.

### Suggested structure

The exact names may follow established repository conventions, but responsibilities must remain equivalent:

```text
src/app/
  core/
    auth/
      auth.service.ts
      auth.guard.ts
      auth.interceptor.ts
      auth.models.ts
    api/
      api-error.mapper.ts
  features/
    auth/
      register/
      login/
    tasks/
      task-list/
      task-create/
      task.service.ts
      task.models.ts
  shared/
  app.routes.ts
```

Do not create generic base components, generic CRUD services, or an unnecessary shared component library.

## Routes

| Route | Access | Behavior |
|---|---|---|
| `/` | Public | Redirect authenticated users to `/tasks`; otherwise redirect to `/login` |
| `/register` | Anonymous | Show the create-user form; authenticated users redirect to `/tasks` |
| `/login` | Anonymous | Show the login form; authenticated users redirect to `/tasks` |
| `/tasks` | Authenticated | Load and display the current user's tasks |
| Unknown route | Public | Redirect according to the same authentication-aware rule used by `/` |

The guard must preserve the originally requested protected URL so a successfully authenticated user can return to it. For this PRD, the usual destination will be `/tasks`.

## Feature 1 — Create user

### User story

As a new user, I want to create an account so that I can authenticate and manage my own tasks.

### UI requirements

The registration page must provide:

- Email field.
- Password field.
- Confirm-password field.
- Submit button.
- Link to the login page.
- Inline validation messages.
- A non-blocking submission indicator.

### Validation

- Email is required and must have a valid email format.
- Password is required and must satisfy the documented backend minimum rule.
- Confirmation is required and must match the password.
- Client-side length limits must match the backend contract.
- The submit button is disabled while the form is invalid or being submitted.

### Behavior

1. Submit the implemented registration request to `POST /api/auth/register`.
2. Prevent duplicate submissions while the request is active.
3. On success, show a short success message and navigate to `/login`.
4. The email may be passed through navigation state or a safe query parameter to prefill the login form; the password must never be preserved.
5. For duplicate email, display the safe message supplied by the API or a generic account-exists message.
6. Map server validation errors to the appropriate fields when possible and show a page-level error for unmapped failures.
7. Never log or persist the password.

### Acceptance criteria

- [ ] A valid form creates a user using the implemented registration endpoint.
- [ ] Password confirmation is validated only in the frontend and is not sent to the backend unless the API contract requires it.
- [ ] Invalid forms do not send HTTP requests.
- [ ] Duplicate submission is prevented.
- [ ] Successful registration navigates to login.
- [ ] Password values are not placed in URLs, logs, local storage, or session storage.
- [ ] Duplicate-email and server-validation errors are displayed without leaking internal details.

## Feature 2 — Login

### User story

As a registered user, I want to log in so that I can access my task workspace.

### UI requirements

The login page must provide:

- Email field.
- Password field.
- Submit button.
- Link to registration.
- Invalid-credential message.
- Submission indicator.

### Behavior

1. Submit credentials to `POST /api/auth/login`.
2. Prevent duplicate submissions.
3. Establish authenticated state from the implemented response contract.
4. If bearer tokens are used, keep the token in a single authentication service and use `sessionStorage` only when reload persistence is required by the expected exercise behavior.
5. Never store credentials or tokens in `localStorage`.
6. Attach the bearer token only to requests targeting the configured application API.
7. Do not attach credentials to arbitrary or third-party URLs.
8. On success, navigate to the preserved protected URL or `/tasks`.
9. On `401`, show a generic invalid-credentials message.
10. On network or server failure, keep the user on the login page and show a retryable error.

### Authentication expiration

- Determine authentication state using the implemented session contract and expiration data.
- Clear expired or rejected credentials.
- When a protected API request returns `401`, clear authentication state and navigate to `/login` with the intended return URL.
- Do not implement refresh-token behavior in this PRD.

### Acceptance criteria

- [ ] Valid credentials establish an authenticated session and navigate to `/tasks`.
- [ ] Invalid credentials do not disclose whether the email or password was incorrect.
- [ ] The auth interceptor attaches credentials only to configured backend API requests.
- [ ] The route guard prevents anonymous access to `/tasks`.
- [ ] A backend `401` clears client authentication and returns the user to login.
- [ ] Passwords and bearer tokens never appear in logs or URLs.

## Feature 3 — Default task grid

### User story

As an authenticated user, I want to see all my tasks immediately so that I understand my current work without an extra action.

### Load behavior

The task-list page must call the implemented list endpoint when:

- Login succeeds and navigation reaches `/tasks`.
- An authenticated user navigates directly to `/tasks`.
- The browser reloads `/tasks` and valid authentication is restored.
- The user chooses an explicit retry after a failed load.

Use the endpoint implemented by PRD-004, normally:

```http
GET /api/tasks
Authorization: Bearer <access-token>
```

Do not send a `userId`; the backend determines the user from authentication.

### Grid requirements

Display one row per task with these columns when supplied by the API:

| Column | Behavior |
|---|---|
| Title | Primary task label |
| Description | Display a readable value; use an em dash when absent |
| Status | Display the API status as a readable label |
| Due date | Format for the user's locale; use an em dash when absent |
| Actions | Contains the delete action |

Task IDs, owner IDs, access tokens, and internal timestamps are not visible grid columns.

### Page states

- **Loading:** show a visible loading state without displaying stale errors.
- **Loaded:** display the grid.
- **Empty:** display “No tasks yet” and a clear create-task action.
- **Failure:** show a concise error and Retry action.
- **Unauthorized:** use the global authentication-expiration behavior.

### Responsive and accessible behavior

- Use semantic table markup for desktop-width presentation.
- On narrow screens, allow horizontal scrolling or a readable responsive row layout without clipping actions.
- Column headers must identify their data.
- Action buttons require accessible names.
- Keyboard users must be able to reach every action.
- Loading and error messages must be announced using appropriate live-region behavior.

### Acceptance criteria

- [ ] `/tasks` automatically requests the current user's task list.
- [ ] No user-selection control or `userId` request parameter is present.
- [ ] Loading, populated, empty, and failure states render correctly.
- [ ] The grid contains title, description, status, due date, and actions.
- [ ] Dates are formatted for display without changing the API value.
- [ ] The grid remains usable at narrow viewport widths.
- [ ] Reloading a valid authenticated session loads the grid again.

## Feature 4 — Create task

### User story

As an authenticated user, I want to create a task so that it appears in my task list.

### UI requirements

Provide a create-task form on the task page or as a route-associated dialog/panel. It must include:

- Title.
- Description.
- Status, defaulting to `Pending`.
- Optional due date.
- Save action.
- Cancel or reset action when the form is displayed separately from the grid.
- Inline validation.
- Submission indicator.

### Validation

Match PRD-002 and the implemented API contract:

- Title is required, trimmed, and limited to 200 characters.
- Description is optional and limited to 2,000 characters.
- Status must be one of the values supported by the API.
- Due date is optional and must be converted to the API's expected offset/UTC format.
- A past due date is allowed.

### Behavior

1. Submit to `POST /api/tasks`.
2. Do not include a user or owner ID.
3. Disable duplicate submission while saving.
4. On success, clear/close the form and ensure the created task appears in the grid.
5. The implementation may insert the server-returned task into the current grid or reload the list. The server response remains authoritative.
6. Show a short success indication.
7. Preserve user input after validation, network, or server failure so the user can correct or retry it.
8. Map server validation errors to form fields when possible.

### Acceptance criteria

- [ ] A valid form creates a task through the implemented endpoint.
- [ ] No owner identifier is sent by the client.
- [ ] Invalid forms do not make an HTTP request.
- [ ] Past due dates are accepted.
- [ ] Duplicate submissions are prevented.
- [ ] The newly created server representation appears in the grid without a full browser reload.
- [ ] Failure preserves entered data and displays a useful error.

## Feature 5 — Delete task

### User story

As an authenticated user, I want to delete one of my tasks so that it no longer appears in my task list.

### Behavior

1. Each task row provides a Delete action.
2. Selecting Delete opens an accessible confirmation that identifies the task by title.
3. Cancel closes the confirmation without sending a request.
4. Confirm calls `DELETE /api/tasks/{taskId}`.
5. Disable the affected row's delete action while the request is active.
6. Do not remove the row before the backend confirms success.
7. On `204 No Content`, remove the row from the grid without a full browser reload.
8. On `404`, remove the stale row and show that the task no longer exists.
9. On other failures, retain the row and display a retryable error.
10. Prevent one failed deletion from blocking unrelated rows.

### Acceptance criteria

- [ ] Canceling confirmation sends no delete request.
- [ ] Confirming sends one request for the selected task ID.
- [ ] The row remains until the server confirms deletion.
- [ ] Successful deletion removes only the selected row.
- [ ] A failed deletion retains the row and reports the error.
- [ ] Concurrent delete clicks for the same row are prevented.
- [ ] The delete confirmation and actions are keyboard accessible.

## API client contracts

Define typed frontend contracts based on the implemented backend schema. Expected conceptual contracts are:

```text
RegisterRequest
  email
  password

LoginRequest
  email
  password

LoginResponse
  accessToken
  expiresAt

CreateTaskRequest
  title
  description
  status
  dueDate

TaskResponse
  id
  title
  description
  status
  dueDate
  createdAt
  updatedAt

TaskListResponse
  items
  page
  pageSize
  totalCount
```

These are conceptual names, not permission to override the implemented OpenAPI contract. Adapt property names and optionality to the actual API.

## API configuration

- Centralize the API base URL.
- Do not hard-code environment-specific server URLs inside components or services.
- For local development, configure an Angular development proxy so calls to `/api` reach the ASP.NET Core API without weakening backend CORS policy.
- Keep production configuration replaceable at build or deployment time according to repository conventions.
- The interceptor must determine API ownership using the configured base URL, not substring matching against arbitrary URLs.

## Error handling

- Parse the backend's ProblemDetails and ValidationProblemDetails contracts through one focused API-error mapper.
- Prefer actionable user messages and keep server trace details out of the UI.
- Field validation errors appear next to their controls when mapping is possible.
- Page-level failures appear in an accessible error region.
- Do not expose stack traces, raw responses, tokens, or internal identifiers.
- Network errors must be distinguishable from validation errors.
- A task operation failure must not silently log out a user unless the API returns `401`.

## Authentication-state behavior

The authentication service must provide a single source of truth for:

- Whether the user is authenticated.
- The current access token when bearer authentication is used.
- Authentication expiration.
- Login.
- Logout/clear-session behavior.

Components must not read or write browser storage directly.

When bearer authentication is required by the existing API:

- Prefer in-memory state.
- Use `sessionStorage` only to meet the page-reload requirement.
- Clear it on logout, expiration, or backend `401`.
- Never use `localStorage` for the access token in this exercise.
- Do not decode token claims to make authorization decisions. The backend remains authoritative.

## User experience requirements

- Provide clear page titles: Register, Login, and My Tasks.
- Show a navigation header on authenticated pages with a logout action.
- Do not show task-management navigation to anonymous users.
- Do not show multiple global spinners that block unrelated interactions.
- Prevent layout shift where practical during loading.
- Preserve create-form input after recoverable errors.
- Use concise, non-technical messages.
- Use consistent visual spacing, form labels, button styles, and focus indicators.

Visual polish should remain modest and professional. Functional clarity is more important than building a design system.

## Accessibility requirements

- Every input has a programmatically associated label.
- Validation messages are associated with their inputs.
- Forms support keyboard submission.
- Focus moves to, or is announced at, the first meaningful error after a failed submission.
- Confirmation UI traps/manages focus correctly if implemented as a modal; a simpler inline confirmation is acceptable.
- Buttons use descriptive accessible names.
- Color is not the only indicator of state or error.
- Text and controls meet reasonable contrast requirements.
- Automated accessibility checks are added when supported by existing tooling, but they do not replace keyboard review.

## Security requirements

- Do not persist passwords.
- Do not write credentials or tokens to logs.
- Do not render API-supplied strings as HTML.
- Rely on Angular interpolation and sanitization; do not use unsafe DOM APIs for task content.
- Do not send user/owner identifiers for task authorization.
- Do not treat the route guard as a security boundary; the backend must still enforce authentication and ownership.
- Attach tokens only to the configured API origin/base path.
- Do not add token refresh, custom token parsing, or cryptography.
- Do not weaken backend CORS or authentication configuration to make development easier.

## Testing strategy

Follow the repository's test conventions. If the frontend is new and no convention exists, use the testing stack generated or officially supported by the chosen Angular version and avoid introducing multiple test runners.

### Service tests

Test API method, URL, body, response mapping, and error behavior for:

- Registration.
- Login.
- List tasks.
- Create task.
- Delete task.

Use Angular's HTTP testing facilities; do not call a live backend in unit tests.

### Authentication tests

Test:

- Authenticated and anonymous state.
- Session restoration.
- Expiration cleanup.
- Guard allow/redirect behavior.
- Preserved return URL.
- Interceptor attachment for the configured API.
- No token attachment for an unrelated URL.
- Global `401` cleanup and login redirect.

### Component tests

Test:

- Registration validation and success/error behavior.
- Login validation and success/error behavior.
- Automatic task loading.
- Loading, populated, empty, and failure grid states.
- Create-task validation, success, and preserved input on failure.
- Delete confirmation cancel, success, `404`, and failure behavior.
- Prevention of duplicate submissions.

### End-to-end tests

If the repository already has an end-to-end test framework, add a focused authenticated journey:

1. Register a unique test user.
2. Log in.
3. Confirm the default task grid loads empty.
4. Create a task.
5. Confirm the task appears in the grid.
6. Delete the task.
7. Confirm the task disappears.

If no end-to-end framework exists, do not add a heavy dependency solely for this PRD. Cover the journey with component/service tests and document the manual verification steps.

## Verification commands

Use the scripts generated by or established for the Angular application. At minimum, equivalent commands must verify:

```bash
npm ci
npm run lint
npm test -- --watch=false
npm run build
```

If the generated project does not define `lint`, either configure the repository-standard linter or document that the command is not available; do not report it as executed.

Also run the relevant backend tests to confirm that any necessary integration configuration did not change API behavior.

## Definition of done

This PRD is complete when:

- [ ] A new Angular application exists in the repository and builds successfully.
- [ ] The README documents prerequisites, API startup, proxy/configuration, frontend startup, tests, and production build.
- [ ] A user can register through the browser.
- [ ] A registered user can log in.
- [ ] Anonymous users cannot navigate to `/tasks`.
- [ ] After login, `/tasks` loads automatically.
- [ ] The current user's tasks appear in a responsive grid.
- [ ] Loading, empty, populated, and failure states are implemented.
- [ ] A user can create a task and see the server-returned task in the grid without a browser reload.
- [ ] A user can cancel or confirm task deletion.
- [ ] Confirmed deletion removes only the selected task after the server succeeds.
- [ ] Authentication expiration and backend `401` behavior return the user to login safely.
- [ ] No task request sends an owner/user ID for authorization.
- [ ] No password or bearer token is logged or placed in a URL.
- [ ] Unit/component tests cover the critical behaviors in this PRD.
- [ ] The Angular production build and non-watch test suite pass.
- [ ] The complete browser journey has been manually verified or covered by an established end-to-end suite.

## Required implementation report

The implementing agent must finish with:

1. **Outcome:** fully implemented, partially implemented, or blocked.
2. **API contract verification:** actual endpoints and DTO differences discovered from the backend.
3. **Files changed:** Angular application files plus any minimal integration configuration.
4. **Acceptance criteria:** a passed/not-satisfied/not-verified table with evidence.
5. **Tests:** commands executed and results.
6. **Security review:** credential storage, interceptor scoping, ownership, rendering, and `401` behavior.
7. **Manual verification:** routes and browser journey exercised.
8. **Remaining work:** unresolved criteria or environmental limitations.

## Agent execution instruction

The agent must read, in order:

1. Repository `CLAUDE.md`.
2. `Task-Management-PRDs/README.md`.
3. This PRD.
4. Backend OpenAPI and implemented authentication/task contracts.

The agent must inspect the repository and verify all dependency PRDs before creating the Angular application. It must follow the generic PRD-execution prompt, implement only this PRD, preserve existing user changes, and stop for material conflicts or missing backend prerequisites.
