# Distributed Systems and Reliability

Remote calls introduce partial failure, duplicated work, latency and uncertainty.

## Timeouts and retries
Every outbound network call needs a bounded timeout. Retry only transient failures, with bounded attempts, exponential backoff and jitter. Avoid multiplying retries across layers. A timeout does not prove that the remote operation failed.

## Idempotency
An operation is idempotent when repeating the same request has the same intended effect as performing it once. For side-effecting commands, persist an idempotency key with the result and enforce uniqueness.

## Transactional outbox
1. Persist business state and an outbox record in one database transaction.
2. A background publisher reads unpublished records.
3. Publish and mark records as dispatched.
4. Consumers deduplicate using stable message identifiers.

Delivery may happen more than once; consumers must be idempotent. Monitor queue depth, age, failures and dead-letter handling.

## Caching
Document key structure, TTL, invalidation and outage behavior. A cache should improve performance, not silently become the source of truth.
