# Backend Engineering Handbook

A code-first handbook for building maintainable backend systems with C# and modern .NET. It combines concise engineering guides with runnable examples, architecture decisions and automated tests.

## Featured implementation

[TaskFlow](samples/TaskFlow/README.md) is a .NET 8 backend demonstrating Clean Architecture, EF Core + PostgreSQL, a transactional outbox, durable RabbitMQ publishing, an independent idempotent worker, retry/DLQ handling, Docker Compose and automated tests.

## Handbook topics

| Area | What is covered |
|---|---|
| Architecture | [Clean Architecture](docs/architecture/README.md), DDD, modular monoliths and [order-processing case study](docs/architecture/real-world-order-processing.md) |
| API design | HTTP resource modeling, pagination, validation and Problem Details |
| Data | [EF Core + PostgreSQL](docs/data/ef-core-postgresql.md), transactions, indexing and migrations |
| Distributed systems | Retries, idempotency, [transactional outbox](docs/distributed-systems/transactional-outbox.md), RabbitMQ delivery and sagas |
| Security | OAuth 2.0, OIDC, [JWT and Keycloak guidance](docs/security/aspnet-core-jwt.md) |
| Testing | Unit, architecture, PostgreSQL integration and RabbitMQ broker tests |
| Observability | [Logs, metrics, traces and readiness](docs/observability/README.md) |
| Delivery | Docker, Compose and GitHub Actions |

## Quick start

Requirements: .NET 8 SDK and Docker Compose.

~~~bash
docker compose -f samples/TaskFlow/compose.yaml up --build
~~~

Then open http://localhost:8080/health/ready. RabbitMQ Management UI is available at http://localhost:15672 with local demo credentials `taskflow / taskflow`. See the [TaskFlow runbook](samples/TaskFlow/README.md) for API examples, broker configuration, database setup, migrations and test commands.

## Repository structure

~~~text
docs/                         Engineering guides and case studies
samples/TaskFlow/
  src/TaskFlow.Domain/        Business model and invariants
  src/TaskFlow.Application/   Use cases and ports
  src/TaskFlow.Infrastructure/EF Core, PostgreSQL, RabbitMQ and outbox
  src/TaskFlow.Api/           HTTP and API composition
  src/TaskFlow.Worker/        Independent RabbitMQ consumer process
  tests/                      Unit and integration tests
.github/workflows/            CI workflows
~~~

## Engineering principles

1. Keep business rules independent from frameworks and infrastructure.
2. Make boundaries explicit without adding abstractions without a reason.
3. Validate input at the edge and enforce invariants in the domain.
4. Design for failure: timeouts, retries, idempotency and observability.
5. Prefer explicit, testable behavior over hidden magic.
6. Measure before optimizing.
7. Document decisions and trade-offs.

## Roadmap

- [x] Establish handbook and engineering principles
- [x] Build Clean Architecture sample API
- [x] Add PostgreSQL persistence and EF Core migration
- [x] Add Dockerfile and Docker Compose development stack
- [x] Add unit and PostgreSQL-backed integration tests
- [x] Add transactional outbox example
- [x] Add durable RabbitMQ publisher with broker confirms
- [x] Add security, observability and order-processing architecture guides
- [x] Add CI for build, tests and container image build
- [x] Add an independent idempotent RabbitMQ consumer with inbox deduplication
- [x] Add exponential retry backoff and dead-letter handling
- [x] Test consumer success, duplicate delivery, poison messages and invalid IDs
- [ ] Add OpenTelemetry exporter and dashboards
- [x] Add dedicated architecture fitness tests

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). MIT licensed — see [LICENSE](LICENSE).
