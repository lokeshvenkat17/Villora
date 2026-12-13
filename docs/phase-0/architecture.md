# Recommended architecture

**Status:** Approved for implementation under ADR 0007 zero-cost limits

## Decision summary

| Concern | Recommendation | Why |
|---|---|---|
| Mobile | React Native, Expo, TypeScript, Expo Router, TanStack Query | One mobile codebase, file-based navigation, managed native workflow, clear server-state handling |
| Admin | Next.js with TypeScript | Mature authenticated operations UI and accessible web components |
| API | ASP.NET Core Web API on .NET 10 LTS | Requested stack, strong validation/security/observability support; .NET 10 is active LTS through 14 Nov 2028 according to [Microsoft's support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |
| Backend shape | Modular monolith, REST `/api/v1` | Lowest operational burden while preserving domain boundaries |
| Persistence | PostgreSQL 19/Npgsql/EF Core, one database, module-owned schemas | Transactions and relational integrity without premature distributed data. PostgreSQL 19 was released on 19 Nov 2026 and is supported for five years, to about Nov 2031, under the [community versioning policy](https://www.postgresql.org/support/versioning/); [Neon supports it](https://neon.com/docs/postgresql/postgres-compatibility). Use the same major version locally, in CI and on every hosted database (owner decision, 2026-12-12) |
| Async work | PostgreSQL outbox plus .NET hosted worker | Reliable push/reminders without Kafka or a separate queue at pilot scale |
| Media | Private S3-compatible quarantine and processed buckets/prefixes; signed direct upload | Keeps large transfer off API and prevents unvalidated objects becoming public |
| Identity | Managed OTP verification behind a narrow provider boundary; app-owned user/authorization records | OTP delivery is outsourced; business roles remain under Villora's control |
| Deployment | Containerized API/worker, managed PostgreSQL, S3-compatible storage, static/managed admin hosting | Simple operations and reversible provider choices |
| Observability | OpenTelemetry-compatible traces/metrics, structured JSON logs, health endpoints | Correlation across API, worker, database, OTP, storage, and push |

Content from linked sources is rephrased for compliance with licensing restrictions.

## Context diagram

```mermaid
flowchart LR
    U[Resident / moderator] --> M[Expo mobile app]
    A[Platform operator] --> W[Next.js admin]
    M --> IDP[Managed OTP identity/verification]
    M --> API[ASP.NET Core modular monolith]
    W --> API
    API --> PG[(PostgreSQL)]
    API --> OBJ[(S3-compatible object storage)]
    API --> OTP[OTP provider when server-orchestrated]
    API --> PUSH[Expo push service]
    WORKER[.NET worker in same deployment] --> PG
    WORKER --> PUSH
    WORKER --> OBJ
```

The OTP connection depends on the selected model. With provider-issued identity tokens, the mobile app completes verification with the provider and the API validates the token. With server-orchestrated OTP, the API starts and verifies challenges and issues Villora sessions.

## Backend module boundaries

One deployable API contains explicit modules. Each module owns commands, validation, policies, entities, EF configuration, endpoints, and its PostgreSQL schema. Cross-module writes go through public application services. Read endpoints may use explicit read models across schemas when necessary.

| Module | Responsibility | Does not own |
|---|---|---|
| Identity | External identity mapping, user state, sessions if app-issued, account deletion workflow | Profiles, village roles |
| Geography | State/district/subdistrict/village reference data and searchable names | Membership |
| Community | Profiles, village memberships, posts, comments, reactions, saves | Official notices |
| Announcements | Notice lifecycle, revisions, corrections, priority, expiry, pinning, verification attribution | General post lifecycle |
| Events | Event lifecycle, organizer ownership, RSVP, reminders | Chat or ticketing |
| Directory | Institutions, contacts, sources, verification dates, correction suggestions | Organization authorization |
| Trust | Organizations, organization membership, verification evidence/status | Directory presentation |
| Moderation | Reports, cases, actions, blocks, suspensions, appeals/contact records | Authentication token validation |
| Media | Upload grants, asset state, image processing metadata, attachment authorization | Post text |
| Notifications | Preferences, devices, inbox, push dispatch, reminder jobs | Announcement truth |
| Administration | Village activation, scoped role assignment, operational views | A bypass around module policies |
| Audit | Append-only security and administrative audit events | General application telemetry |

Avoid a shared `Common` dumping ground. A small shared kernel may contain IDs, clocks, result/error primitives, actor context, pagination, and domain-event contracts only.

## Request and write flow

1. Edge/runtime terminates TLS and applies coarse request limits.
2. API validates the bearer token or Villora session and resolves an immutable internal `UserId`.
3. Endpoint binds a typed request and runs syntactic and semantic validation.
4. An authorization policy loads server-side role/membership/resource data. `selectedVillageId` from a token, header, body, or client store is treated only as requested context.
5. Module application service executes one transaction.
6. Durable state and any outbox events commit together.
7. API returns a resource or RFC 9457 problem response with a correlation ID.
8. Worker claims outbox records using `FOR UPDATE SKIP LOCKED`, performs side effects, records attempts, and retries with bounded exponential delay.

Do not introduce MediatR, a generic repository, CQRS infrastructure, or an event bus by default. Plain application services and EF Core are sufficient. Add an abstraction only when it protects a real boundary such as clock, storage, OTP, push, or authorization.

## Data access and migrations

- Use EF Core with Npgsql.
- Maintain one migration sequence and one migration executable/command for the database, even though tables live in schemas.
- Keep migrations in source control and apply them as a release step, never automatically on every API replica startup.
- Use optimistic concurrency (`xmin` or explicit version) on content edited by operators.
- Use transactions for aggregate state and outbox writes.
- Use database constraints for uniqueness, valid ranges, one-active-state rules, and referential integrity where possible.
- Use UTC instants in storage. Preserve event IANA time-zone ID and render in the user's locale.
- Use `citext` or normalized search columns selectively. Do not assume English-only case folding works for all scripts.
- Begin with PostgreSQL full-text/trigram search for names and short content. Add a search service only after measured relevance or load proves necessary.

### Trade-off: one DbContext or one per module

Use **one application DbContext with module-grouped entity configurations and schema ownership** for Phase 1. It makes cross-module transactions, migrations, Testcontainers tests, and operational debugging simpler. Multiple contexts give stronger compile-time separation but complicate migrations, cross-module transactions, and read composition. If the codebase grows enough that accidental coupling becomes a recurring problem, split contexts inside the same database before considering services.

## API design

- JSON REST API under `/api/v1`; generate OpenAPI from code and fail CI on unreviewed breaking changes.
- Cursor pagination for feeds, comments, announcements, directory results, reports, and audit logs.
- `Idempotency-Key` on retry-prone create/finalize operations.
- RFC 9457 Problem Details with stable Villora error codes.
- Explicit DTOs. Never serialize EF entities.
- Short-lived signed upload URLs. No permanent public bucket write access.
- HTTP caching (`ETag`/`If-None-Match`) for stable directory and geography reads where useful.
- Correlation ID accepted/generated at the boundary and propagated to logs/outbox dispatch.
- Server-generated IDs using UUID v7 if supported consistently by the selected libraries/runtime; otherwise UUID v4. Do not expose sequential database keys.

See [api-contract.md](api-contract.md).

## Mobile architecture

### Navigation

```text
Root
├── (public)
│   ├── language
│   ├── sign-in
│   ├── verify-otp
│   └── legal-and-help
├── (onboarding)
│   ├── profile
│   ├── village-search
│   └── membership-intent
└── (app)
    ├── home
    ├── community
    ├── create
    ├── notifications
    └── more
        ├── village-memberships
        ├── saved
        ├── profile-and-privacy
        ├── notification-preferences
        ├── blocked-users
        └── help-and-account-deletion
```

Details for posts, announcements, events, directory entries, reports, and village selection are stack routes over the tabs. The center Create action opens an accessible action sheet containing only currently authorized content types.

### State

- TanStack Query owns remote server state and bounded persisted query caches.
- Component/local reducers own transient UI state.
- A small secure auth store holds refresh/session material; never put tokens in general async storage or query caches.
- Local SQLite can hold offline drafts, recent-resource metadata, and a bounded feed cache. Do not mirror the complete server database.
- Mutation queues are limited to drafts and explicitly retryable actions. Show `pending`, `failed`, and `sent` states.
- Restore the last selected village as a preference, then confirm it against `/me/context`; do not infer access from the local value.

### Internationalization

Use ICU-capable message formatting, `expo-localization`, and locale-aware date/number formatting. Translation keys are semantic, not copied English text. Telugu and English must be complete at release. User-generated content keeps its original language and may carry an author-selected language tag.

### Design system

Use shared design **tokens**, not a forced cross-platform component library. Mobile and web components have different semantics. Default reference tokens:

| Token | Default |
|---|---|
| Primary | `#176B45` |
| Deep green | `#123A2B` |
| Accent | `#EB892F` |
| Information | `#2878AB` |
| Page background | `#F7FBF4` |
| Surface | `#FFFFFF` |
| Border | `#D9E4DD` |

Tokens also define spacing, type scale, radii, elevation, focus, motion, and semantic colors. Never place text directly over detailed illustrations. Support font scaling without clipped controls. Prefer Noto Sans and the relevant Noto script fonts after app-size and rendering tests.

## Admin architecture

- Next.js TypeScript app with authenticated routes and server/API communication through the same public API contract.
- Do not connect Next.js directly to PostgreSQL or use a privileged database service key.
- Role-aware navigation hides unavailable tools, while the API remains the authority.
- Desktop-first responsive layouts, keyboard operation, visible focus, screen-reader names, paginated tables, and confirmation for consequential actions.
- Every moderation/verification action requires a reason; sensitive actions show actor scope and produce an audit event.
- Avoid a generic all-powerful CRUD console. Each operational screen follows domain policy.

## Authentication and authorization

Authentication proves control of a phone number at a point in time. It does not prove name, age, residence, office, or organization authority.

Authorization uses:

- authenticated internal user ID;
- account status and suspension state;
- active village membership where policy requires it;
- code-defined permission;
- role assignment scope (`platform`, `village`, or `organization`);
- resource village and ownership;
- organization verification state for verified notices;
- announcement/event lifecycle state.

Platform-admin access should require stronger authentication than resident access before production. At minimum, require a separate staff identity policy and phishing-resistant MFA/passkeys where the provider supports it. High-impact actions should be re-authenticated and audited.

## Media security

1. Client asks API for an upload grant with declared MIME type, byte count, hash, and purpose.
2. API checks identity, permission, quota, count, and size, then returns a short-lived signed URL to a random quarantine key.
3. Client compresses/resizes and uploads.
4. Client calls finalize with the asset ID, not an arbitrary object key.
5. Worker verifies actual bytes, decodes and re-encodes allowed image formats, strips metadata, creates thumbnails, and moves/copies to a final private location.
6. Attachment becomes visible only in `Ready` state. Serve through signed reads or a controlled CDN origin.

Reject SVG, archives, executable formats, and user video in MVP. Set strict pixel, dimension, and decompression limits. Never trust extension or client MIME type.

## Privacy, moderation, and audit

- Collect the minimum profile. Phone is never public by default.
- Store canonical phone only if operationally needed, encrypted at application or database boundary; store a keyed hash for equality lookup/rate-limit correlation.
- Do not put message text, phone numbers, OTPs, access tokens, full IPs, or signed URLs in ordinary logs.
- Separate public profile fields from private account data.
- Account deletion immediately disables sign-in and starts a documented purge/anonymization workflow. Legal/security retention exceptions must be purpose-limited and time-bounded.
- Reports create a case or attach to an existing open case. Moderators see only villages in scope.
- Audit records include actor, effective scope, action, target, reason code, timestamp, correlation ID, and redacted change summary. They are append-only to the application.
- Verification stores evidence metadata privately. Public UI shows status, verifier category, scope, and last verified date, not private documents.
- Obtain Indian legal review for the DPDP Act/Rules, intermediary obligations, grievance handling, child access, and retention before public launch. The [MeitY cyber-security overview](https://www.meity.gov.in/cyber-security) identifies the DPDP Act 2023 and IT Intermediary Rules as relevant frameworks; this architecture document is not legal advice.

## Rate limiting and abuse controls

Apply separate policies to OTP start/verify, account creation, upload grants, posting, comments, reactions, reports, village search, admin actions, and anonymous endpoints. Combine per-IP, per-phone keyed hash, per-user, and per-device signals where lawful and proportionate. Return generic OTP responses to reduce account enumeration. Add spend alerts and hard provider caps. Do not rely on edge limits alone.

## Health and observability

- `/health/live`: process health only.
- `/health/ready`: database and required configuration; avoid making optional external providers take the API out of rotation.
- `/health/startup`: migration/version readiness where hosting supports it.
- Structured logs include timestamp, level, event ID, trace/correlation ID, module, route template, result, duration, and internal actor ID where appropriate.
- Metrics: request rate/latency/errors, database pool, outbox age/backlog/failures, notification receipt outcomes, OTP starts/success/failure/spend guard, upload rejection/processing, moderation queue age.
- Distributed traces cover API, Npgsql, object storage, and provider HTTP calls without sensitive payloads.

## Repository organization

```text
/
├── .kiro/
│   ├── specs/villora-foundation/
│   └── steering/
├── apps/
│   ├── mobile/                 # Expo app
│   └── admin/                  # Next.js console
├── services/
│   └── api/
│       ├── src/
│       │   ├── Villora.Api/    # composition root and HTTP boundary
│       │   ├── Villora.Modules.Identity/
│       │   ├── Villora.Modules.Geography/
│       │   ├── Villora.Modules.Community/
│       │   ├── Villora.Modules.Announcements/
│       │   ├── Villora.Modules.Events/
│       │   ├── Villora.Modules.Directory/
│       │   ├── Villora.Modules.Trust/
│       │   ├── Villora.Modules.Moderation/
│       │   ├── Villora.Modules.Media/
│       │   ├── Villora.Modules.Notifications/
│       │   ├── Villora.Modules.Administration/
│       │   ├── Villora.Modules.Audit/
│       │   └── Villora.SharedKernel/
│       └── tests/
│           ├── Villora.UnitTests/
│           ├── Villora.IntegrationTests/
│           └── Villora.ArchitectureTests/
├── packages/
│   ├── design-tokens/          # platform-neutral token source
│   ├── api-client/             # generated TS client; no handwritten DTO fork
│   ├── localization/           # shared messages where appropriate
│   └── tooling/                # lint/format TS config only when useful
├── contracts/
│   └── openapi/
├── infra/
│   ├── compose/
│   ├── containers/
│   └── deployment/             # chosen provider config after approval
├── docs/
│   ├── phase-0/
│   ├── operations/
│   └── adr/
└── .github/workflows/
```

Use a single repository because contracts, coordinated releases, and a small team outweigh independent repository permissions. Use pnpm workspaces for TypeScript packages and the .NET solution independently. Do not introduce Nx/Turborepo until build times show a need.

## Local development

Docker Compose should run PostgreSQL, an S3-compatible local service (for example MinIO), and optional mail/provider fakes. Run API/mobile/admin processes natively for fast reload. Provide deterministic seed data with fictional people and villages clearly marked as test data. Never copy production personal data to local environments.

## Deployment shape

### Zero-cost preview, accepted

- One Render Free container runs the API and opportunistic hosted worker and serves static-exported Next.js admin assets from the same origin.
- One Neon Free project provides PostgreSQL and, where its regional beta is available, S3-style Object Storage.
- Firebase configured test phone numbers provide preview authentication without real SMS.
- Expo Free provides low-priority Android builds and best-effort push within its quota.
- Android APKs are distributed directly to named testers; no app store or custom domain is used.
- Free services may sleep, cold-start, suspend, restart, or change terms. No availability, RPO, or RTO is promised.
- Scheduled event reminders and critical alerts are disabled because free compute cannot guarantee wake-up or delivery.

The hard limits, no-charge controls, and stop conditions are defined in `infrastructure-and-costs.md`.

### Funded production later

Move to always-on container compute, managed PostgreSQL with automated backups, durable S3-compatible storage, real managed OTP, store distribution, and production observability only after a separate budget approval. Preserve the same container, PostgreSQL, S3, identity-boundary, and outbox interfaces so this is a deployment change rather than a rewrite.

### Growth triggers

Do not scale or enable paid plans automatically. Ask for explicit budget approval when real SMS, app stores, more testers, always-on jobs, stronger recovery, larger storage/transfer, or safety-relevant notices become necessary. A move to microservices still requires independent scaling/deployment/team ownership evidence, not feature count.

## Key trade-offs

| Choice | Benefit | Cost/risk | Decision |
|---|---|---|---|
| Modular monolith | Simple deploys and transactions | Requires boundary discipline | Recommend |
| Free Render + Neon | ₹0 preview with .NET/PostgreSQL/S3-style boundaries | Cold starts, hard quotas, beta storage, no production SLA | Accepted for closed preview only |
| PostgreSQL outbox | Preserves reliable production handoff design | Scheduled work cannot run while free API sleeps | Keep; process opportunistically in preview |
| Provider-neutral identity mapping | Later real-OTP migration without replacing users | Small boundary and mapping table | Recommend |
| Firebase test phone numbers | No SMS cost; exercises OTP UI/token validation | Does not verify a real phone or India delivery | Accepted for named preview testers only |
| Direct media upload | Lower API bandwidth | More states and processing | Recommend within strict free quota |
| Native Expo development build | Reliable native auth/push integration | Cannot rely on Expo Go | Recommend within EAS Free quota |
| One application DbContext | Simple transactions/migrations | Weaker compile-time isolation | Recommend for Phase 1 |
| Android direct distribution | No store fee | Manual installs, no public discovery/updates | Accepted for preview |
| Manual seed of 1–3 villages | Minimal data/storage work | Not scalable and requires careful official IDs | Accepted for preview |

## Recommended changes before implementation

1. Replace the reference bottom tabs `Orders`, `Sell/List`, and `Messages` with MVP destinations.
2. Replace commerce-oriented global search with community/village search.
3. Keep the illustrated hero outside the daily critical-information path.
4. Define `membership`, `resident`, `follower`, and `selected village` separately.
5. Show demo labels instead of verified-organization badges during the preview.
6. Exclude critical alerts until funded infrastructure and authority policy exist.
7. Pilot offline drafts and bounded recent cache instead of general offline sync.
8. Use test phone numbers only; run an India OTP proof after a real-SMS budget is approved.
## Initial maintained-library baseline

Resolve and pin exact patch versions in lockfiles at Phase 1A, after approval. Use stable/LTS releases only and record license/maintenance/runtime checks in the pull request. As of this plan:

- **Backend:** .NET 10 LTS, EF Core 10, and Npgsql EF provider 10. Npgsql publishes an [EF provider 10 release](https://www.npgsql.org/efcore/release-notes/10.0.html), aligned with the selected runtime.
- **HTTP shape:** ASP.NET Core Minimal APIs grouped by module. They keep endpoint registration close to each module without controller inheritance. Controllers remain acceptable if implementation evidence shows filters/conventions are clearer.
- **Validation:** prefer the .NET 10 [`Microsoft.Extensions.Validation`](https://learn.microsoft.com/en-us/aspnet/core/validation/overview) pipeline for request shape/object-graph validation, with explicit application/domain policy for state and authorization. It supports Minimal APIs and asynchronous validation. Do not use the unsupported `FluentValidation.AspNetCore` automatic integration. FluentValidation core with explicit asynchronous invocation remains an alternative if the built-in approach becomes unreadable for real request rules.
- **Mobile:** use the supported stable Expo line at scaffold time. On 31 October 2026, [Expo SDK 58](https://expo.dev/changelog/sdk-58) is the current release and includes React Native 0.88. OTP/push require development/release builds rather than assuming Expo Go parity.
- **Admin:** use Next.js 16 Active LTS or the current Active LTS at scaffold time. The [Next.js support policy](https://nextjs.org/support-policy) lists 16.x as Active LTS and recommends Active or Maintenance LTS, not canary, for production.
- **Client state/localization:** TanStack Query, `expo-localization`, an ICU-capable i18next setup, `expo-secure-store`, and `expo-sqlite`, each on the version compatible with the chosen Expo SDK.
- **Testing:** the current stable xUnit, ASP.NET Core test host, Testcontainers for PostgreSQL/object-storage integration where useful, React Native Testing Library, the current Expo-supported JS test runner, Playwright for admin, and a proof-tested mobile E2E tool such as Maestro.

Do not copy a generic starter's dependency set. Add packages per approved slice, keep native dependencies compatible with Expo, and reject abandoned wrappers when platform or maintained core libraries suffice.