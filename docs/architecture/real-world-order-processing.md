# Case Study: Order Processing Backend

This example shows how to reason about a backend that accepts orders, reserves stock, collects payment and communicates with fulfillment.

## Bounded contexts

| Context | Owns | Example responsibility |
|---|---|---|
| Ordering | Order aggregate | Validate checkout and track order state |
| Inventory | Stock items and reservations | Reserve/release stock |
| Payments | Payment intent and transaction | Authorize, capture, refund |
| Fulfillment | Shipment and dispatch | Prepare and ship an order |
| Notifications | Delivery preferences | Send email/SMS notifications |

A bounded context is a modeling boundary. It does not automatically require a separately deployed microservice.

## Synchronous request path

1. API authenticates the caller and validates the checkout contract.
2. Ordering application use case checks cart and pricing rules.
3. Ordering persists an order in `Pending` state.
4. The same transaction stores an `OrderPlaced` outbox event.
5. API returns 202 Accepted with an order resource URL when processing continues asynchronously.

## Asynchronous workflow

~~~text
Order API
   |
   v
Order DB + Outbox
   |
   v
Outbox Dispatcher ---> Event Broker
                          |
             +------------+------------+
             |            |            |
             v            v            v
          Inventory     Payments    Notifications
             |            |
             +-----+------+
                   |
                   v
            Order status events
                   |
                   v
             Order projection
~~~

The workflow is a saga: each step has a durable state transition and a compensating action. If payment is declined after stock was reserved, release the reservation. If fulfillment cannot proceed after capture, follow a deliberate refund or manual-review policy.

## Important invariants

- A client retry must not create two orders: require an idempotency key and enforce uniqueness.
- An order cannot be captured twice: make payment commands idempotent.
- Stock reservation must not drive available inventory below zero: enforce it atomically in the inventory store.
- Events may be duplicated or delayed: consumers must deduplicate and tolerate out-of-order delivery.
- Order status must not claim shipment before fulfillment confirms it.

## Operational concerns

- Trace a request across HTTP, database and broker boundaries with a correlation/trace ID.
- Alert on pending order age, outbox backlog, payment failure rate and inventory reservation expiry.
- Keep PII out of event payloads unless downstream consumers need it.
- Design replay and manual reconciliation procedures before production launch.

## Architecture decision

Start with a modular monolith if one team owns the workflow and independent deployment/scaling is not yet justified. Split contexts into services only when team ownership, isolation, scale or release cadence provides a measurable benefit.
