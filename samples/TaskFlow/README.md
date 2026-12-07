# TaskFlow: Clean Architecture + PostgreSQL + RabbitMQ

TaskFlow is a .NET 8 backend demonstrating Clean Architecture, EF Core persistence, PostgreSQL, a transactional outbox, durable RabbitMQ publishing, Docker Compose and automated tests.

## Architecture

~~~text
HTTP API
   |
   v
Application use case ---> Domain aggregate
   |
   v
PostgreSQL transaction
   | task update + outbox record
   v
Outbox Dispatcher
   |
   v
RabbitMQ topic exchange ---> durable taskflow.events queue
                                      |
                                      v
                              TaskFlow.Worker
                                      |
                                      v
                              Idempotent Consumer
                                      |
                                      v
                         PostgreSQL inbox + handler effects

Failed deliveries ---> bounded retries ---> durable dead-letter queue
~~~

The Application layer defines the publisher port. Infrastructure implements it with RabbitMQ.Client. The API and Application layers do not depend on RabbitMQ types.

## Run the complete stack

Requirements: Docker Desktop or Docker Engine with Compose.

From the repository root:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml up --build
~~~

Services:
- API: http://localhost:8080
- Liveness: http://localhost:8080/health/live
- Readiness: http://localhost:8080/health/ready
- RabbitMQ Management UI: http://localhost:15672
- RabbitMQ AMQP: localhost:5672

Local RabbitMQ credentials: `taskflow / taskflow`. These are development-only credentials.

API examples:
- List tasks: GET http://localhost:8080/api/tasks
- Create task: POST http://localhost:8080/api/tasks with JSON body `{"title":"Review an execution plan"}`
- Complete task: POST http://localhost:8080/api/tasks/{id}/complete

Completing a task writes its state change and outbox event in one PostgreSQL transaction. The background dispatcher publishes the JSON event to the durable `taskflow.events` topic exchange. RabbitMQ confirms the publish before the outbox record is marked processed. A separately deployed `TaskFlow.Worker` receives messages with manual acknowledgements and a prefetch of one. It inserts the RabbitMQ message ID into the PostgreSQL `inbox_messages` table in the same transaction as its handler work. A duplicate message ID is skipped and acknowledged.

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

Unit and architecture tests need no external services:

~~~bash
dotnet test samples/TaskFlow/TaskFlow.sln --filter FullyQualifiedName~TaskFlow.Tests
~~~

The integration test suite requires PostgreSQL and RabbitMQ. Start both services:

~~~bash
docker compose -f samples/TaskFlow/compose.yaml up -d postgres rabbitmq
~~~

Bash:

~~~bash
export TASKFLOW_TEST_CONNECTION="Host=localhost;Port=5432;Database=taskflow_test;Username=taskflow;Password=taskflow"
export TASKFLOW_RABBITMQ_URI="amqp://taskflow:taskflow@localhost:5672/%2f"
dotnet test samples/TaskFlow/TaskFlow.sln
~~~

PowerShell:

~~~powershell
$env:TASKFLOW_TEST_CONNECTION="Host=localhost;Port=5432;Database=taskflow_test;Username=taskflow;Password=taskflow"
$env:TASKFLOW_RABBITMQ_URI="amqp://taskflow:taskflow@localhost:5672/%2f"
dotnet test samples/TaskFlow/TaskFlow.sln
~~~

The integration fixture applies migrations and clears the sample API tables before each API test. Consumer integration tests use unique RabbitMQ exchanges/queues and unique message IDs. Never point the test suite at a database containing data you need to keep. The RabbitMQ publisher integration test declares an isolated exchange and queue, publishes an event, and verifies the broker-delivered message properties and body. The worker creates its inbox and processed-event tables idempotently at startup. Processing failures are republished with an incremented retry header up to three times, using exponential backoff (1, 2, then 4 seconds); exhausted or invalid messages are published to the durable `taskflow.events.dlq` queue. Retry and dead-letter publishes use publisher confirms before the original delivery is acknowledged.

## Configuration

| Setting | Default |
|---|---|
| `RabbitMq:Uri` | `amqp://guest:guest@localhost:5672/%2f` |
| `RabbitMq:Exchange` | `taskflow.events` |
| `RabbitMq:Queue` | `taskflow.events` |
| `RabbitMq:DeadLetterExchange` | `taskflow.events.dlx` |
| `RabbitMq:DeadLetterQueue` | `taskflow.events.dlq` |
| `RabbitMq:Consumer:Enabled` | `false` in appsettings; enabled in Compose |
| `Outbox:Enabled` | `false` in appsettings; enabled in Compose |

Use environment variables or a secret manager for deployed environments. Do not commit real broker credentials.

## Database migrations

The initial migration is checked in. For later migrations, install the matching .NET 8 EF tool and run:

~~~bash
dotnet tool install --global dotnet-ef --version 8.0.34

dotnet ef migrations add DescriptiveMigrationName \
  --project samples/TaskFlow/src/TaskFlow.Infrastructure/TaskFlow.Infrastructure.csproj \
  --startup-project samples/TaskFlow/src/TaskFlow.Api/TaskFlow.Api.csproj
~~~

Review generated migration code before applying it. In production, apply schema changes in a controlled deployment/migration job rather than concurrently from every API replica.

## Delivery guarantees

RabbitMQ exchange and queue are durable; messages are persistent; the publisher waits for broker confirms. The outbox remains at-least-once: a crash after broker confirmation but before the PostgreSQL processed marker commits can cause a duplicate. The publisher includes the outbox ID as AMQP `MessageId`; the consumer uses that ID as the primary key in its inbox table. The inbox insert and handler work share a PostgreSQL transaction, so a rolled-back handler does not leave a false processed marker. Messages are acknowledged only after the transaction commits. The `task.completed` handler persists a processed-event record in the same transaction as the inbox insert, providing a concrete, testable side effect.

## Project map

- `src/TaskFlow.Domain`: task aggregate and invariants
- `src/TaskFlow.Application`: use cases and persistence/messaging ports
- `src/TaskFlow.Infrastructure`: EF Core, Npgsql, RabbitMQ publisher, idempotent consumer and outbox worker
- `src/TaskFlow.Api`: HTTP endpoints and API composition root
- `src/TaskFlow.Worker`: independently hosted RabbitMQ consumer process and worker container
- `tests/TaskFlow.Tests`: unit and architecture tests
- `tests/TaskFlow.IntegrationTests`: PostgreSQL API, RabbitMQ publisher, consumer idempotency, retry and dead-letter integration tests
