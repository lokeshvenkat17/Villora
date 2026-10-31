# Villora architecture guardrails

- Use React Native with Expo and Expo Router for mobile, Next.js TypeScript for admin, and ASP.NET Core Web API on .NET 10 LTS for backend.
- Use TanStack Query for remote client state and an ICU-capable internationalization layer.
- The backend is a modular monolith. Do not add microservices, Kubernetes, Kafka, distributed sagas, or an external broker without measured need and an approved ADR.
- PostgreSQL/Npgsql/EF Core is the system of record. Use one database, module-owned schemas, one migration authority, and one application DbContext for Phase 1.
- Keep modules explicit: Identity, Geography, Community, Announcements, Events, Directory, Trust, Moderation, Media, Notifications, Administration, and Audit.
- Cross-module writes use public application services. Cross-schema read models are allowed when explicit. Do not reach into another module's internals.
- Do not introduce generic repositories, MediatR/CQRS infrastructure, a broad shared `Common` project, or base-class frameworks by default.
- Use a PostgreSQL transactional outbox and bounded hosted worker for external side effects. Handlers must tolerate at-least-once processing.
- Use S3-compatible private object storage. Upload to quarantine with short-lived signed grants; validate/re-encode/strip metadata before an asset is attachable.
- API base path is `/api/v1`; use explicit DTOs, OpenAPI, opaque cursor pagination, RFC 9457 Problem Details, stable error codes, and idempotency for retry-prone writes.
- Generate the TypeScript API client from reviewed OpenAPI. Do not maintain duplicate handwritten contract models.
- Store UTC instants and preserve IANA event time-zone IDs.
- Start search with PostgreSQL. Add a search service only after measured shortcomings.
- Share design tokens, API contracts, and appropriate localization assets between clients. Do not force one UI component implementation across native and web.
- Mobile local persistence is limited to secure auth material, bounded recent cache, and explicit drafts. Do not build full offline replication.
- Production schema migrations run as a controlled release step, not automatically from every app replica.
- Proposed architecture records in `docs/phase-0/adr` remain non-binding until marked Accepted.

## Accepted zero-cost preview profile

- ADR 0007 is Accepted. The deployed preview must remain at ₹0/$0.
- Use one Render Free .NET service serving static-exported Next.js admin assets, one Neon Free PostgreSQL project with S3-style Object Storage beta when available, Firebase configured test phone numbers, and Expo Free.
- Do not attach payment methods, enable overages, purchase a domain, send real SMS, or publish through app stores without explicit approval.
- Configure application soft limits below provider quotas and stop/suspend affected capabilities rather than incur cost.
- The free API can sleep. Process outbox/media jobs opportunistically while awake; do not claim dependable schedules.
- Scheduled event reminders, Critical alerts, real verification badges, public self-registration, production SLO/RPO/RTO, and iOS device distribution are deferred.
- Android preview builds are distributed directly to named adult testers.
- If Neon Object Storage beta is unavailable or ceases to be hard-free, use a text-only preview rather than an unapproved metered replacement.