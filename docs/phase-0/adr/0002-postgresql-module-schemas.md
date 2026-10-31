# ADR 0002: Use one PostgreSQL database with module-owned schemas

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner

## Context

Villora needs relational integrity, transactions, search, pagination, audit, and reliable job state. A modular monolith benefits from one transactional database. Multiple EF contexts or databases would make migrations, cross-module read models, and atomic outbox writes harder during MVP.

## Decision

Use managed PostgreSQL with Npgsql and EF Core. Use one application `DbContext` and one ordered migration authority for Phase 1. Group entity configurations by module and place tables in module-owned PostgreSQL schemas. Cross-module writes occur through application services. Explicit read models may join schemas.

Use database constraints and indexes for durable invariants. Store UTC instants and event IANA time zones. Limit JSONB to bounded/versioned variable details, audit, and outbox payloads.

## Consequences

### Positive

- Straightforward transactions, migrations, integration tests, backup, and restore.
- PostgreSQL can support initial name/content search and outbox work.
- Schema names make ownership visible without distributed data.

### Negative

- One DbContext gives weaker compile-time isolation than per-module contexts.
- Cross-schema joins can become accidental coupling.
- Database is a shared scaling/failure resource.

## Rejected alternatives

- **Database per module:** operational and consistency cost is premature.
- **DbContext per module now:** stronger isolation but complicates migration order, shared transactions, and composed reads.
- **Document database:** weakens relational constraints and does not match access patterns.
- **External search cluster:** additional infrastructure before relevance/load evidence.

## Guardrails

Architecture tests and review enforce module references. Migrations must not casually write another module's owned tables. All integration tests use PostgreSQL, not SQLite.

## Revisit when

Accidental coupling persists despite enforcement, a module needs independent data lifecycle/scale, or migration ownership becomes a bottleneck. Split contexts inside the same database before splitting databases.