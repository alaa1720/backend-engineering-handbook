# Transactional Outbox

TaskFlow demonstrates the outbox pattern when a task is completed.

## Why it exists

A database update and a message broker publish are two independent operations. Publishing before committing can emit an event for a transaction that later rolls back. Publishing after committing can lose the event if the process crashes before publication.

## Sample flow

1. Load the task and apply the state transition.
2. Add a `task.completed` outbox record to the same DbContext.
3. Call `SaveChangesAsync`; EF Core commits the task update and outbox insert in one database transaction.
4. A hosted dispatcher reads pending outbox messages.
5. The publisher sends the event; only after the publisher returns successfully is the message marked processed.

## Delivery semantics

This is an at-least-once design. If a publisher succeeds and the process crashes before the processed marker is committed, the event can be published again. Consumers must be idempotent, usually by storing processed message IDs or applying a unique business key.

The sample's `LoggingIntegrationEventPublisher` is an intentionally simple sink so the workflow runs without a broker. Replace it with a RabbitMQ, Azure Service Bus or Kafka adapter for real delivery. Do not treat a log entry as durable broker acknowledgement.

## Production hardening

- Use bounded batches and a sensible polling interval.
- Add retry backoff, dead-letter handling and operator replay.
- Track age of oldest pending message and dispatch failures.
- Consider row locking / `SKIP LOCKED` when multiple dispatchers run concurrently.
- Protect payloads from secrets and unnecessary personal data.
- Version event contracts and retain compatibility during rolling deployments.
