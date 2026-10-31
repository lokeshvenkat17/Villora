# Villora Phase 0 planning

**Status:** Phase 0 approved; zero-cost preview profile accepted  
**Prepared:** 31 October 2026  
**Revised:** 31 October 2026 for ₹0 deployment  
**Scope:** Planning only. No application code, cloud account, or infrastructure resource has been created.

## Recommendation in one page

Villora should launch as a trusted village noticeboard, calendar, directory, and conversation space. The first release should optimize one question: **Can a person understand what matters in a selected village and act on it within one minute, even on a weak connection?**

The recommended system is a mobile-first React Native/Expo app, a separate Next.js operations console, and a .NET 10 modular-monolith API backed by PostgreSQL and S3-compatible object storage. Modules stay explicit inside one deployable backend and one database. A transactional outbox and an in-process worker support reliable notifications without Kafka or microservices.

A selected village is a display preference, never an authorization claim. Every protected operation must derive the user from a validated identity token and evaluate resource ownership, active membership, scoped role assignments, and resource village on the server.

For the current ₹0 constraint, deploy only a closed preview: one Render Free .NET service, Neon Free PostgreSQL and S3-style Object Storage beta, Firebase configured test phone numbers with no SMS, Expo Free builds/push, provider subdomains, and direct Android APK distribution. The service may sleep, cold-start, suspend at quotas, and lose recent data. It has no availability or recovery commitment.

Limit the preview to 1–3 manually curated villages and named adult testers. Public self-service registration, real SMS OTP, app-store distribution, critical alerts, dependable event reminders, verified badges, and production reliability are deferred until a budget is explicitly approved.

## Document map

| Document | Purpose |
|---|---|
| [Product and scope](product-and-scope.md) | Refined vision, requirements, MVP, exclusions, success measures, and requirement challenges |
| [Architecture](architecture.md) | System design, repository layout, module boundaries, security, privacy, operations, and trade-offs |
| [Domain and database model](domain-model.md) | Aggregates, roles, PostgreSQL schemas, relationships, invariants, and retention |
| [API contract outline](api-contract.md) | REST conventions, endpoint families, authorization, pagination, uploads, and errors |
| [Authentication options](authentication-options.md) | Managed OTP choices, integration models, recommendation, and proof criteria |
| [Infrastructure and costs](infrastructure-and-costs.md) | Accepted ₹0 preview topology, hard free limits, deferred capabilities, and upgrade triggers |
| [Testing strategy](testing-strategy.md) | Test layers, quality gates, accessibility, security, and pilot validation |
| [Roadmap](roadmap.md) | Approval gates and phase-wise delivery slices |
| [Decisions required](decisions-required.md) | Contradictions, ambiguities, recommendations, and owner decisions |
| [Kiro steering plan](steering-plan.md) | Active steering files, inclusion rules, and maintenance plan |
| [Architecture decision records](adr/) | Proposed decisions that become accepted only after approval |
| [Kiro requirements](../../.kiro/specs/villora-foundation/requirements.md) | Testable product and non-functional requirements |
| [Kiro design](../../.kiro/specs/villora-foundation/design.md) | Phase 1 technical design derived from the requirements |
| [Kiro tasks](../../.kiro/specs/villora-foundation/tasks.md) | Ordered, unchecked implementation plan |

## Architecture decisions

ADRs 0001–0007 are **Accepted** as of 31 October 2026.

1. Use a modular monolith, not microservices.
2. Use PostgreSQL with module-owned schemas and one EF Core migration authority.
3. Keep identity provider-neutral. The preview uses Firebase configured test phone numbers with no SMS; funded-production provider selection remains deferred.
4. Upload images directly to a private quarantine bucket through short-lived signed URLs.
5. Use a PostgreSQL transactional outbox and hosted worker; process opportunistically while free compute is awake.
6. Separate build-time app identity from configurable runtime branding.
7. Use hard-capped free services and stop capabilities rather than incur any charge.

## Phase transition

Phase 0 is complete and approved. Phase 1 implementation has not started. Provider accounts and infrastructure resources have not been created. Begin the first implementation slice only on an explicit implementation request, while preserving ADR 0007's ₹0 controls.