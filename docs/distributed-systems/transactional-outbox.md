# Transactional Outbox with RabbitMQ

TaskFlow uses the transactional outbox pattern to publish task events to RabbitMQ without coupling the application use case to a broker client.

## Why it exists

A database update and a message broker publish are two independent operations. Publishing before committing can emit an event for a transaction that later rolls back. Publishing after committing can lose the event if the process crashes before publication.

## Sample flow

1. The application loads the task and applies the state transition.
2. It adds a `task.completed` outbox record to the same EF Core DbContext.
3. `SaveChangesAsync` commits the task update and outbox insert in one PostgreSQL transaction.
4. The hosted outbox dispatcher reads a bounded batch of pending messages.
5. The RabbitMQ publisher sends each event to the durable `taskflow.events` topic exchange.
6. The publisher waits for a broker publisher confirmation. Only after confirmation does the dispatcher mark the outbox row processed.

The exchange routes events by event type, for example `task.completed`. The sample declares a durable queue named `taskflow.events` and binds it with `#` so it receives all event types.

## Message contract

The message body is the original JSON payload stored in the outbox. AMQP properties include:

- `MessageId`: outbox message GUID, for consumer deduplication
- `Type`: event type / routing key
- `ContentType`: `application/json`
- `DeliveryMode`: persistent

The exchange and queue are durable, and the publisher uses publisher confirms. This protects against treating an unconfirmed publish as complete; it does not create exactly-once delivery.

## Delivery semantics

This is an at-least-once design. If RabbitMQ confirms a message and the process crashes before the processed marker is committed to PostgreSQL, the event can be published again. The standalone `TaskFlow.Worker` consumer is idempotent: it inserts the message ID into PostgreSQL's `inbox_messages` table and applies its handler effect in the same transaction. Duplicate IDs are acknowledged without repeating the handler effect.

The worker uses manual acknowledgements and a prefetch of one. It applies exponential retry backoff (1, 2, then 4 seconds), confirms each retry publish before acknowledging the original delivery, and sends exhausted or invalid messages to a durable dead-letter queue. If retry/DLQ publishing fails, it requeues the original delivery rather than discarding it. Integration tests cover successful handling, duplicate delivery, poison-event rollback, exhausted retries and invalid message IDs.

## Local broker

The Compose stack starts RabbitMQ with the management UI:
- AMQP: `localhost:5672`
- Management UI: `http://localhost:15672`
- Local demo credentials: `taskflow / taskflow`

The URI, exchange and queue are configurable through `RabbitMq:Uri`, `RabbitMq:Exchange` and `RabbitMq:Queue`. Use a secret manager and dedicated credentials outside local development.

## Production hardening

- Use bounded batches and a sensible polling interval.
- Add an operator-controlled dead-letter replay workflow; the sample currently routes messages to the DLQ but does not implement replay.
- Track age of oldest pending message, publish failures and broker availability.
- Use a multi-instance-safe claim/lease or row-locking strategy before running multiple dispatchers.
- Protect payloads from secrets and unnecessary personal data.
- Version event contracts and retain compatibility during rolling deployments.
- Keep business side effects in the same database transaction as the inbox insert; use an outbox for any follow-up external side effects.
