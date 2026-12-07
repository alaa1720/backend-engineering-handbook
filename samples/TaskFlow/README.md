# TaskFlow: Clean Architecture + PostgreSQL sample

TaskFlow is a .NET 8 backend demonstrating maintainable architecture, EF Core persistence, PostgreSQL, Docker Compose, unit tests, PostgreSQL-backed integration tests and a transactional outbox.

## Architecture

~~~text
TaskFlow.Api
   | HTTP endpoints / composition root
   v
TaskFlow.Application
   | use cases + repository / messaging ports
   v
TaskFlow.Domain
   | Task aggregate and business invariants

TaskFlow.Infrastructure
   | EF Core + Npgsql + PostgreSQL + outbox dispatcher
   +------------------------------> Application / Domain
~~~

The dependency direction points inward. Infrastructure implements the ports defined by Application.

## Run the complete stack

Requirements: Docker Desktop or Docker Engine with Compose.

From the repository root:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml up --build
~~~

API:
- Liveness: http://localhost:8080/health/live
- Readiness: http://localhost:8080/health/ready
- List tasks: GET http://localhost:8080/api/tasks
- Create task: POST http://localhost:8080/api/tasks with JSON body `{"title":"Review an execution plan"}`
- Complete task: POST http://localhost:8080/api/tasks/{id}/complete

Stop the stack:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml down
~~~

Remove the local PostgreSQL volume only when you intentionally want to delete the demo database:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml down -v
~~~

The credentials in Compose and appsettings are local-demo credentials only. Do not reuse them outside a development environment.

## Run tests

Unit tests need no database:

~~~bash
dotnet test samples/TaskFlow/TaskFlow.sln --filter FullyQualifiedName~TaskFlow.Tests
~~~

Integration tests require a PostgreSQL database. Start the Compose database, then set a connection string for a dedicated disposable test database:

PowerShell:

~~~powershell
docker compose -f samples/TaskFlow/compose.yaml up -d postgres
$env:TASKFLOW_TEST_CONNECTION="Host=localhost;Port=5432;Database=taskflow_test;Username=taskflow;Password=taskflow"
dotnet test samples/TaskFlow/TaskFlow.sln
~~~

Bash:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml up -d postgres
export TASKFLOW_TEST_CONNECTION="Host=localhost;Port=5432;Database=taskflow;Username=taskflow;Password=taskflow"
dotnet test samples/TaskFlow/TaskFlow.sln
~~~

The integration fixture applies migrations and clears the sample tables before each test. Never point it at a database containing data you need to keep.

## Database migrations

The initial migration is checked in. For later migrations, install the matching .NET 8 EF tool and run:

~~~bash
dotnet tool install --global dotnet-ef --version 8.0.34

dotnet ef migrations add DescriptiveMigrationName \
  --project samples/TaskFlow/src/TaskFlow.Infrastructure/TaskFlow.Infrastructure.csproj \
  --startup-project samples/TaskFlow/src/TaskFlow.Api/TaskFlow.Api.csproj
~~~

Review generated migration code before applying it. In production, apply schema changes in a controlled deployment/migration job rather than concurrently from every API replica.

## Outbox behavior

Completing a task writes the task state and a `task.completed` outbox record in one EF Core save/transaction. The optional hosted dispatcher is enabled in Compose. Its default publisher is a logging adapter for demonstration; replace it with a broker adapter for real cross-service delivery. The pattern is at-least-once, so consumers must be idempotent.

## Project map

- `src/TaskFlow.Domain`: task aggregate and invariants
- `src/TaskFlow.Application`: use cases, DTOs and persistence/messaging ports
- `src/TaskFlow.Infrastructure`: EF Core, Npgsql, migrations and outbox worker
- `src/TaskFlow.Api`: HTTP endpoints and composition root
- `tests/TaskFlow.Tests`: unit tests
- `tests/TaskFlow.IntegrationTests`: HTTP + PostgreSQL integration tests
