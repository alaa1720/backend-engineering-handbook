# HTTP API Design

Use resource-oriented paths and consistent semantics.

| Method | Path | Purpose |
|---|---|---|
| GET | /api/tasks | List tasks |
| GET | /api/tasks/{id} | Retrieve one task |
| POST | /api/tasks | Create a task |
| PUT | /api/tasks/{id} | Replace a task |
| PATCH | /api/tasks/{id} | Partially update a task |
| DELETE | /api/tasks/{id} | Delete a task |

Use status codes intentionally: 201 with Location for creation, 400 for invalid input, 404 for missing resources, 409 for state conflicts and 500 for unexpected failures.

Use RFC 9457 Problem Details for stable error responses. Never expose stack traces, SQL errors, secrets or internal implementation details.

## Review checklist
- Request and response contracts are explicit.
- Validation errors are actionable.
- Authorization is checked for the target resource.
- Pagination has documented defaults and maximums.
- Error responses are consistent.
- Logs carry trace/correlation identifiers without sensitive payloads.
