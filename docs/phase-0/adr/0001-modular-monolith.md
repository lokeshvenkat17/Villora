# ADR 0001: Use an ASP.NET Core modular monolith

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner
- **Decision owner:** Product/technical owner

## Context

Phase 1 includes identity, villages, community content, notices, events, directory, moderation, media, and notifications. The expected team and pilot load do not require independent deployment or scaling. Cross-feature transactions and a low operations budget matter.

## Decision

Build one ASP.NET Core Web API deployable on .NET 10 LTS. Organize code into explicit business modules with internal boundaries and a small shared kernel. Run background work in a hosted worker that can later be deployed separately from the same codebase.

Modules communicate through public application services and durable in-process/outbox events where appropriate. They do not access another module's internal types or write its tables directly.

## Consequences

### Positive

- One deployment, observability path, security boundary, and release process.
- Simple relational transactions and lower hosting/operational cost.
- Modules preserve a path to later extraction if team/scale evidence appears.

### Negative

- Boundary enforcement relies on project references, architecture tests, and review.
- A bad deploy or resource leak can affect all modules.
- Independent scaling is limited until worker/module extraction.

## Rejected alternatives

- **Microservices:** add service discovery, distributed authorization, event delivery, schema ownership, CI/CD, and on-call cost without a demonstrated need.
- **Single unstructured application project:** simplest initially but invites coupling and weak ownership.
- **Serverless function per endpoint:** fragments transactions/observability and increases provider coupling for this domain.

## Revisit when

A module has materially different scaling/security/release ownership, database contention cannot be addressed within PostgreSQL, or independent teams need independent deployment. Feature count alone is not a trigger.