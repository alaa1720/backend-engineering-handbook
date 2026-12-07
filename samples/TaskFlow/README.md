# TaskFlow sample API

A small ASP.NET Core 8 API demonstrating a testable application service, domain model, in-memory repository and HTTP endpoints.

## Run

~~~bash
dotnet run --project src/TaskFlow.Api
~~~

## Endpoints
- GET /health
- GET /api/tasks
- POST /api/tasks with JSON body: {"title":"Read about idempotency"}
- GET /api/tasks/{id}
- POST /api/tasks/{id}/complete

The in-memory store resets when the process stops. PostgreSQL persistence is a planned next milestone.
