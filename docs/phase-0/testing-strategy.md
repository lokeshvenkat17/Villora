# Testing and release strategy

**Status:** Approved strategy for the zero-cost preview

## Preview qualification

The zero-cost deployment validates only its enabled surface. Use configured test phone numbers, named adult accounts, approved contributors/organizers, Demo/Preview organizations, opportunistic jobs, direct Android builds, and free-provider quota/cold-start behavior. Do not test or claim real SMS delivery, Critical alerts, real verification, scheduled reminder reliability, app-store distribution, availability SLO, or production RPO/RTO as preview capabilities.

## Goals

Testing must prove business rules, village-scoped authorization, API compatibility, migration safety, weak-network behavior, accessibility, and operational recovery. Coverage percentage is diagnostic, not a release goal.

## Test layers

### Backend unit tests

Test pure rules without database or network:

- membership and selected-village invariants;
- role/scope permission decisions;
- announcement priority, publish, correction, pin, and expiry transitions;
- event time/RSVP/reminder rules;
- directory verification freshness;
- moderation action and reversal rules;
- deletion/retention decisions;
- notification preference selection;
- media state transitions;
- cursor and idempotency semantics.

Use real domain objects and plain fakes for clocks/IDs. Do not mock EF Core query behavior.

### Backend integration tests

Use ASP.NET Core test hosting and Testcontainers PostgreSQL, including Npgsql-specific behavior. Test:

- endpoints through HTTP, authentication, validation, and Problem Details;
- every protected action with allowed and cross-village denied cases;
- EF mappings, constraints, indexes needed by behavior, transactions, and concurrency;
- migrations from the last released schema and a clean database;
- outbox atomicity, claiming, retry, poison handling, and duplicate delivery tolerance;
- provider adapters against deterministic local fakes;
- signed upload grant/finalize flow with local S3-compatible storage where practical;
- account disable/deletion session revocation.

No SQLite substitute for PostgreSQL integration tests.

### Architecture tests

Automate dependency rules:

- modules do not reference another module's infrastructure/internal namespace;
- API composition root may reference modules, but domain layers do not reference ASP.NET/EF/provider SDKs;
- shared kernel remains allow-listed;
- admin/mobile never share server secrets or database code.

### API contract tests

- Generate OpenAPI from the running API.
- Lint schema and operation metadata.
- Compare against the accepted baseline for breaking changes.
- Generate the TypeScript client and compile mobile/admin consumers.
- Verify stable problem codes and pagination examples.
- Run consumer smoke tests for representative endpoints.

### Mobile tests

Use unit/component tests for:

- localized rendering and missing-key detection;
- font scaling and long Telugu/English strings;
- loading, empty, stale, offline, error, pending-write, and retry states;
- village switch semantics and visible context;
- draft persistence/recovery;
- low-data image behavior;
- accessible labels, roles, state, and focus movement;
- authentication timeout/resend/invalid-code flows with provider fakes.

Use a small end-to-end smoke suite on release builds, preferably Maestro or an equivalent maintained tool after a proof:

1. Select language, OTP test login, profile, village.
2. Read an important announcement and its source/history.
3. Create an offline draft, reconnect, publish once.
4. Comment/react/save/report/block.
5. Find a directory contact and view source/freshness.
6. RSVP to an event; scheduled reminder configuration is a funded-pilot test.
7. Switch village and confirm content/context changes without gaining unauthorized actions.
8. Change notification privacy settings and request account deletion.

Run critical journeys on at least one agreed low-end Android device; emulators alone do not represent memory, font, radio, or image constraints.

### Admin tests

- Component tests for reason-required actions, scope indicators, tables/forms, keyboard behavior, and concurrency errors.
- Playwright smoke flows for moderator queue, directory correction, announcement correction, organization verification, role assignment, suspension/reversal, and audit lookup.
- Every E2E fixture must prove a cross-village denial, not only hidden navigation.

## Accessibility validation

Automated checks find only part of the risk. Release validation includes:

- Android TalkBack and iOS VoiceOver for critical user journeys;
- keyboard-only and screen-reader admin use;
- 200% text/font scaling without clipped actions or lost content;
- contrast review against WCAG 2.2 AA;
- touch targets at least 44×44 points;
- focus order after route/modal/action-sheet changes;
- status announcements for OTP timers, uploads, errors, queued drafts, and refresh;
- Telugu glyph, line-break, truncation, and mixed-number rendering;
- reduced-motion behavior and no information conveyed by color alone.

## Security tests

### Automated

- Authorization matrix tests per endpoint and resource state.
- Insecure direct object reference tests across users, villages, and organizations.
- OTP enumeration, resend, brute-force, replay, and rate-limit tests using fakes/sandbox.
- Refresh-token rotation/reuse and disabled-user tests if Villora sessions are used.
- Upload extension/MIME mismatch, oversized dimensions, decompression limits, arbitrary key, expired grant, double-finalize, and attachment ownership tests.
- Injection, mass assignment, over-posting, unsafe markdown/link, and log-redaction tests.
- Dependency, secret, container, and IaC scanning in CI.
- Admin recent-authentication and audit emission tests for high-impact operations.

### Manual before public pilot

- Threat-model review for auth, media, moderation, notifications, and account deletion.
- Focused penetration/security assessment by a qualified reviewer.
- Abuse drills: OTP spend attack, coordinated false reports, compromised moderator, malicious image, scraped directory, and critical-alert misuse.
- Verify privacy policy behavior against actual provider retention and logs.

## Performance and weak-network tests

Test with representative data volume, not empty tables:

- Feed keyset pagination under a village with high content volume.
- Home composition query count and payload size.
- Village/name search in Telugu/English and alternate spellings.
- Announcement publish burst and notification outbox backlog.
- Image upload/processing and thumbnail delivery.
- Moderation queue filters and audit pagination.
- PostgreSQL connection pool under horizontal API load.

Network profiles:

- 2G-like high latency and low throughput;
- intermittent disconnect during read, upload, and accepted-but-response-lost write;
- offline launch with cache;
- expensive/low-data mode;
- provider timeout and retry-after behavior.

Proposed pilot performance gates are in `product-and-scope.md`. Capture device, dataset, build type, network profile, and percentile when reporting results.

## Localization testing

- CI fails on missing Telugu or English interface keys, duplicate keys, invalid ICU messages, and placeholder mismatches.
- Pseudolocale checks expansion and layout before translations arrive.
- Dates, times, numbers, and plural forms use locale formatters.
- A fluent Telugu reviewer validates meaning, tone, government/local terminology, and line wrapping.
- Search tests cover Unicode normalization and local/alternate place names.
- User-generated content is never labeled as translated unless it actually is.

## Migration testing

For every release with schema changes:

1. Apply all migrations to an empty database.
2. Restore a sanitized representative previous-version fixture and migrate forward.
3. Run invariants and critical queries.
4. Measure lock/rewrite time for material tables.
5. Document rollback. Prefer forward-fix for additive schema; use expand/migrate/contract for destructive changes.
6. Back up production and verify migration authority before deploy.

Migrations run once as a controlled release job. App replicas do not race to migrate at startup.

## CI quality gates

### Pull request

- Format/lint/type check C# and TypeScript.
- Backend unit, integration, and architecture tests.
- Mobile/admin unit/component tests.
- OpenAPI generation, lint, diff, and client compile.
- Dependency vulnerability and secret scanning.
- Container build and non-root/config checks when container files change.
- Translation completeness and accessibility static checks.

### Main/release candidate

- Build signed-like release artifacts without production secrets.
- E2E smoke against staging.
- Migration rehearsal.
- Performance smoke and payload budgets.
- Manual accessibility and security checklist for affected critical journeys.
- Software bill of materials and image scan.

### Production

- Human approval for first releases.
- Database backup/restore point verified.
- Migration job, then API/worker deploy, then smoke checks.
- Progressive rollout where provider supports it.
- Monitor errors, p95, outbox age, push failures, OTP spend, and database saturation.
- Defined rollback/forward-fix owner.

## Deployment strategy

Use immutable container images identified by digest and environment-specific configuration. Build once and promote the same image. Mobile releases use EAS development/preview/production profiles with separate app identifiers/credentials where needed. Over-the-air updates may change JavaScript/assets only within platform and Expo runtime compatibility; security-sensitive or native changes require store builds.

Do not deploy on every merge to production during the pilot. Automatically deploy staging, then promote an approved release candidate.

## Test data and privacy

- Use synthetic users, numbers supplied by provider test facilities, fictional content, and clearly marked villages.
- Never use production database copies in local/CI.
- If a staging reproduction needs real metadata, minimize and irreversibly anonymize under an approved process.
- Screenshots, traces, and test artifacts must redact phone numbers, tokens, signed URLs, precise IPs, and private verification evidence.
- Set short CI artifact retention.

## Release acceptance checklist

A logical slice is complete only when:

- acceptance criteria pass;
- server authorization and cross-village denial tests pass;
- OpenAPI and generated client agree;
- relevant accessibility and localization states are reviewed;
- weak-network/error behavior is visible and recoverable;
- logs/metrics/audit events are adequate and redacted;
- migration and rollback/forward-fix are documented;
- security review finds no unresolved critical/high issue;
- user/admin documentation and the Kiro spec are updated.