# Backend Observability

Observability helps answer what happened, where it happened and why it happened.

## Logs

Use structured logs with stable property names. Include request/trace identifiers, outcome, dependency name and elapsed time. Do not log passwords, bearer tokens, connection strings or full sensitive payloads.

## Metrics

Start with a small set of actionable signals:
- HTTP request rate, error rate and latency percentiles.
- Database connection failures and query duration.
- Outbox pending count, oldest-message age and dispatch failures.
- Queue depth and consumer processing time when a broker is introduced.

## Traces

Propagate W3C trace context across HTTP and messaging boundaries. Create spans for significant business operations and external dependencies. Avoid high-cardinality metric labels such as user IDs or order IDs.

## Sample outbox logs

The TaskFlow dispatcher logs event type, message ID and payload in a local teaching adapter. Do not log full event payloads in production. Replace the logging publisher with a real broker adapter and add OpenTelemetry instrumentation/export according to the observability platform.

## Operational readiness checklist

- [ ] Health endpoints distinguish liveness from readiness.
- [ ] Alerts are tied to user impact and SLOs.
- [ ] Logs are searchable and structured.
- [ ] Traces cross service boundaries.
- [ ] Sensitive data is redacted.
- [ ] Dashboards include database and outbox health.
