# Villora foundation technical design

**Status:** Approved  
**Requirements:** #[[file:requirements.md]]  
**Architecture:** #[[file:../../../docs/phase-0/architecture.md]]  
**Domain/database:** #[[file:../../../docs/phase-0/domain-model.md]]  
**API:** #[[file:../../../docs/phase-0/api-contract.md]]  
**Security/testing:** #[[file:../../../docs/phase-0/testing-strategy.md]]

## Design objective

Deliver a community-first mobile service and operations console with clear village boundaries, minimal infrastructure, reliable side effects, safe images, provider-managed OTP, and an extensible but non-speculative domain model.

## System topology

```mermaid
flowchart TB
  Mobile[Expo mobile app] -->|HTTPS JSON + bearer/session| API[ASP.NET Core /api/v1]
  Admin[Next.js admin] -->|HTTPS JSON + staff auth| API
  API --> DB[(PostgreSQL)]
  API --> Store[(S3-compatible private storage)]
  API --> Auth[Managed OTP/identity]
  Worker[.NET hosted worker] --> DB
  Worker --> Store
  Worker --> Push[Expo Push]
  DB -->|outbox rows| Worker
```

The backend is one modular-monolith deployable for Phase 1. The worker may run in the API process at low pilot volume and can be separated without changing domain boundaries.

## Module design

Each module contains:

```text
Module/
├── Domain/          # entities, value objects, pure policies/events
├── Application/     # use-case services, commands/queries, ports, DTO mapping
├── Infrastructure/  # EF configuration, provider adapters
├── Endpoints/       # route registration, request/response contracts
└── Module.cs        # DI and endpoint registration
```

This is a guideline, not a requirement to create empty layers. Small modules can have fewer folders. Do not add a generic repository, mediator, event-bus facade, or base entity hierarchy unless it removes observed duplication without hiding behavior.

Module ownership and PostgreSQL schemas are defined in `docs/phase-0/architecture.md` and `domain-model.md`.

## Authorization design

`ActorContext` contains immutable internal user ID, authentication/session ID, authentication time, and staff-auth strength. It does not treat selected village or mutable role claims as authority.

A policy receives `ActorContext` and server-loaded resource/context:

```text
Authorize(permission, actor, resource?)
  -> check authenticated
  -> check user enabled and applicable suspension
  -> derive target village/organization from persisted resource or route lookup
  -> check ownership or active scoped assignment
  -> check active membership where product policy requires
  -> check resource lifecycle and verification state
  -> allow/deny with non-sensitive reason code
```

Endpoints may hide inaccessible resources as `404` where disclosure would leak existence. Authorization decisions for sensitive admin actions emit audit metadata, but routine denied reads do not create unbounded audit volume.

## Main flows

### Onboarding and village context

1. App loads build-time brand profile and runtime-safe brand config.
2. User chooses Telugu/English.
3. Managed provider verifies phone.
4. API maps provider subject to internal user and checks status.
5. User creates minimal profile.
6. App searches server-side geography and creates a village relationship with intent.
7. API sets selected village only after confirming active relationship.
8. `/me` bootstrap returns user, selected village, active relationships, and allowed high-level capabilities.

Changing selected village repeats step 7. Every later resource operation still performs its own policy check.

### Community post with image and offline draft

1. App stores a local draft before network work.
2. App compresses/resizes images and requests upload grants.
3. API checks quota/purpose/membership and issues short-lived quarantine uploads.
4. App uploads and finalizes assets.
5. Worker validates/re-encodes/strips metadata and creates thumbnails.
6. App creates post with ready asset IDs and an idempotency key.
7. API authorizes target village, commits post and events, and returns canonical resource.
8. App marks draft sent. A timeout leaves it pending and reconciles with the same key.

### Announcement publish/correct

1. Authorized publisher creates/edits a draft.
2. Publish policy loads role scope, organization verification if claimed, priority permission, expiry/source, and expected version.
3. Transaction creates immutable revision, advances current revision, changes lifecycle, writes audit and outbox.
4. Home/feed reads current active revision.
5. A material correction creates a new revision with reason and predecessor; old revision remains history.

### Event reminder

1. User sets RSVP/reminder.
2. API validates event state and time and stores reminder.
3. Scheduler/worker claims due reminders, re-checks event state and current preference, creates in-app notification and outbox delivery.
4. Push dispatcher sends with idempotent delivery identity, records receipt, retries transient failures, and invalidates dead tokens.

### Report and moderation

1. Reporter submits target type/ID/category.
2. API loads target, derives village, checks visibility/rate limits, creates report and groups/open case.
3. Moderator query filters by current scoped assignment.
4. Action policy verifies scope/action authority and requires reason.
5. Transaction changes target moderation state where needed and writes action/audit/outbox.
6. Reversal references prior action; no audit record is overwritten.

### Account deletion

1. User confirms after recent authentication.
2. API disables account, revokes refresh families/devices, suppresses notifications, creates deletion request/outbox, and returns status.
3. Worker deletes/anonymizes fields/resources according to approved policy and records only redacted completion evidence.
4. Backup restoration procedures replay deletion records before exposure.

## Persistence design

- PostgreSQL is the system of record.
- One EF Core `DbContext` and migration authority serve Phase 1; entity configurations are grouped by module and tables use module schemas.
- Transactions cover one use case. Cross-module writes call public application services and share an explicit transaction only when atomicity is required.
- Outbox rows commit with state that requires external side effects.
- Reads use EF projections or named SQL read models for composed feed/admin queries. No separate read database.
- Optimistic versions protect operator-edited resources.
- UTC instants plus event time zone avoid local-time ambiguity.
- JSONB is limited to versioned, category-specific display details and outbox/audit payloads. Core authorization/search columns stay relational.

## Outbox design

States: available, claimed through lease, processed, retry scheduled, terminal/manual review.

- Worker selects due rows with `FOR UPDATE SKIP LOCKED` in bounded batches.
- Processing is at-least-once; handlers and downstream delivery records use deterministic idempotency identities.
- Exponential retry is bounded and jittered.
- Permanent/provider-invalid failures are classified, not endlessly retried.
- Metrics expose oldest pending age, count, attempts, terminal failures, and handler duration.
- Retention job removes processed rows after the approved operational window.

No Kafka/queue is needed until measured backlog, isolation, or delivery semantics justify it.

## Mobile client design

- Expo Router groups public, onboarding, and authenticated tab routes.
- TanStack Query owns server data, invalidation, pagination, and bounded persisted cache.
- Secure OS storage holds refresh/session material; memory holds access token where practical.
- SQLite holds drafts and bounded recent metadata/content. Cache rows include fetched/expiry times and user/village partition.
- Query keys always include resource village and user partition where personalized.
- Logout/account change clears sensitive caches and drafts according to explicit user choice/policy.
- Low-data mode prevents automatic full-image fetch and prefetch.
- Native development builds are required for production-like push and likely OTP SDK testing.

## Admin client design

- Next.js routes use the public admin API, not the database.
- Session handling avoids exposing tokens to browser JavaScript where the selected identity architecture supports secure HTTP-only cookies/BFF behavior; final pattern follows the auth ADR.
- Tables use server pagination/filtering and preserve accessible labels/focus.
- Action dialogs show target, scope, consequence, reason field, and expected version.
- UI capability checks improve usability only; API checks decide.

## API and error design

See `docs/phase-0/api-contract.md`.

- RFC 9457 Problem Details with stable `code` and `traceId`.
- 422 for semantic validation, 409/412 for state/version/idempotency conflict, 429 with Retry-After.
- Idempotency keys are scoped to actor+route and bound to request hash.
- Opaque keyset cursor carries stable sort values and integrity protection.
- Sensitive endpoints are no-store. Reference endpoints use ETag where safe.

## Security design

### Trust boundaries

Untrusted inputs include mobile/admin requests, tokens until validated, upload bytes, object metadata, provider callbacks, imported geography files, user text/links, notification tokens, and all client context values.

Controls:

- strict DTO allow-lists and semantic validation;
- parameterized EF/Npgsql access;
- server authorization on every protected operation;
- signed upload grants and byte revalidation;
- output encoding and safe link schemes;
- provider webhook signature verification/replay window where used;
- route-specific rate limits and OTP spend controls;
- secret manager and least-privilege storage/database credentials;
- redaction by construction in logs/audit;
- dependency/container/secret scanning;
- separate production accounts/projects and credentials.

### Threat priorities

1. Cross-village IDOR and role-scope escalation.
2. OTP pumping, account enumeration, SIM-swap/session takeover.
3. Forged verified source or critical alert.
4. Malicious/oversized image and public quarantine access.
5. Moderator account compromise and unaudited actions.
6. Scraping/exposure of phone and directory contacts.
7. Duplicate/incorrect writes on weak networks.
8. Push leakage on lock screens and stale device tokens.

The feature threat model must be updated with each slice.

## Privacy and compliance design

- Minimize profile and relationship data; separate public/private DTOs.
- Encrypt retained phone and push token data; keyed hashes support lookup/abuse correlation.
- Store verification evidence privately with purpose-specific access.
- Define retention jobs and deletion state machine before collecting the data class.
- Inventory subprocessors and cross-border handling.
- Obtain Indian legal review for DPDP/Rules, intermediary/grievance obligations, child access, DLT messaging, and public contact consent.
- Avoid analytics SDKs until an event/data-purpose review approves them.

## Accessibility and localization design

Default visual tokens adapt the supplied warm off-white, green, and orange identity. Semantic colors and focus states have tested contrast. Components expose names, roles, state, hints only where useful, dynamic text, minimum targets, and reduced-motion behavior.

Telugu/English strings use semantic keys and ICU formatting. Content fields carry BCP 47 language tags where useful. Place names support alternates. No business rule branches on Telugu or a specific state.

## Performance design

- Home is one compact composition endpoint, not multiple waterfall requests.
- Feed uses keyset cursor and thumbnail DTOs.
- Database indexes follow village/status/time access paths.
- Avoid total counts on feed pages.
- Direct media transfer bypasses API.
- Client cache uses size/count/age bounds and partitioning.
- Search starts with PostgreSQL normalized/trigram strategy; measured results decide future search service.
- Push fan-out occurs asynchronously in batches and never blocks announcement publication.

## Deployment and operations

Pilot/preview recommendation and costs are in `docs/phase-0/infrastructure-and-costs.md`. The current deployment profile is a closed ₹0 preview, not production.

- Immutable API image on Render Free and a controlled migration step.
- Static-exported Next.js admin assets served by the API origin.
- Neon Free PostgreSQL and S3-style Object Storage beta within hard/soft quotas.
- Firebase configured test phone numbers; no real SMS or public registration.
- `/health/live`, `/health/ready`, structured redacted logs, metrics, traces, and correlation.
- Manual provider snapshot/local encrypted export before risky schema changes; recent preview data loss is accepted.
- Provider free subdomains and Android direct distribution; no app stores.
- Production later uses distinct database, bucket, secrets, signing keys, push credentials, and real OTP tenant after budget approval.

## Design alternatives rejected for Phase 1

| Alternative | Reason |
|---|---|
| Microservices | Adds deployment, data consistency, tracing, and operations cost without team/scale need |
| Kubernetes | No scheduling/platform need that managed containers cannot meet |
| Kafka/external broker | PostgreSQL outbox meets initial reliability and throughput |
| Full offline replication | Conflict, privacy, storage, and correctness cost exceeds stated draft/cache need |
| Generic content/listing supertype | Hides distinct trust and lifecycle rules and encourages future-scope tables |
| Dynamic permission builder | Harder to audit/test; code-defined permission catalogue is safer |
| Search cluster | PostgreSQL search is sufficient until measured otherwise |
| Cross-platform shared UI component package | Mobile and web semantics differ; share tokens/contracts/localization instead |
| Custom OTP generation | Unnecessary security, fraud, and delivery burden |

## Correctness properties to test

1. No selected-village value alone can authorize any protected operation.
2. A village-scoped assignment cannot read/action another village's restricted resources.
3. Retrying an idempotent create with the same request creates at most one resource.
4. A media asset not `Ready` can never become a visible attachment.
5. Published announcement revisions are never updated or deleted through application paths.
6. Critical alert publication implies a valid narrow permission, source, expiry, and audit event.
7. Committing a side-effect-requiring change implies an outbox record in the same transaction.
8. Reprocessing an outbox item does not create duplicate user-visible state beyond allowed at-least-once push behavior.
9. Account disablement/deletion prevents refresh and new protected writes despite stale clients.
10. Public DTOs and normal logs never contain protected account/evidence/token fields.

## Approval status

Phase 0, ADRs 0001–0007, all zero-cost preview decisions, and D22/D24 owner assignments were approved on 31 October 2026. Phase 1 implementation has not started. Official village-source validation, named tester selection, baseline devices, support channel, and quota configuration remain implementation-readiness tasks. Real SMS/provider selection, Critical alerts, scheduled reminders, app stores, and production recovery remain future funded decisions.