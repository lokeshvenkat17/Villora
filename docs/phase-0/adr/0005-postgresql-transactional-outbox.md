# ADR 0005: Use a PostgreSQL transactional outbox

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner

## Context

Publishing notices, event reminders, moderation results, media processing, and deletion can require asynchronous work. Directly calling push/storage providers inside a database transaction risks long requests and partial success. A message broker adds operations before pilot volume justifies it.

## Decision

Write an outbox record in the same PostgreSQL transaction as state that requires a side effect. A .NET hosted worker claims due rows in bounded batches using leases and `FOR UPDATE SKIP LOCKED`, runs typed handlers, records attempts, and schedules bounded jittered retries. Handlers and notification deliveries are idempotent because processing is at least once.

The worker initially runs beside or within the modular monolith and can deploy separately later. Keep terminal failures visible for operator action. Do not place unnecessary personal data in payloads.

## Consequences

### Positive

- No lost side-effect intent after committed domain changes.
- No broker/service cost for pilot.
- PostgreSQL backup/observability includes work state.

### Negative

- Polling adds database work and delivery latency.
- Cleanup, leases, poison handling, and idempotency are required.
- PostgreSQL remains a shared bottleneck at very high fan-out.

## Rejected alternatives

- **Call provider before/after commit with no outbox:** permits inconsistent state and lost delivery.
- **Kafka/RabbitMQ/cloud queue now:** adds infrastructure and still requires transactional handoff/outbox.
- **Database cron only:** poor application-level retry/classification/testing for diverse handlers.

## Revisit when

Outbox backlog/DB load exceeds approved limits, handlers need independent ownership or delay semantics, or an external queue materially improves reliability. Keep the outbox as transactional handoff even if a broker is added.