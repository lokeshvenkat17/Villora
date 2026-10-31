# Villora implementation tasks

**Status:** Approved implementation plan; Phase 1 not started  
**Rule:** The deployed preview must remain at ₹0. Do not add a payment method, paid plan, metered overage, real SMS, custom domain, or app-store release without explicit product-owner approval.

## Preview delivery boundary

The zero-cost preview implements only the safe subset documented in `docs/phase-0/decisions-required.md` and `infrastructure-and-costs.md`. Tasks for real SMS, Critical alerts, real verification badges, scheduled reminders, production recovery/SLOs, app stores, and broad public registration remain deferred even if their target contracts are designed.

## 0. Approval and external readiness

- [x] 0.1 Approve product scope, reference-design adaptations, explicit exclusions, zero-cost limitations, and success criteria. (R1–R22)
- [x] 0.2 Record delegated zero-cost preview decisions D1–D15, D19, D21-preview, and D23. (R3–R7, R10–R21)
- [x] 0.3 Accept ADRs 0001–0007. (R7, R10, R16, R20)
- [x] 0.4 Record conservative preview defaults for D16–D18 and D20. (R4, R13, R15, R19, R21)
- [x] 0.5 Assign the product owner to D22 operational roles and D24 free-provider account ownership. (R3, R13, R15, R19, R20)
- [ ] 0.6 Validate authoritative codes/sources and manually seed only the approved 1–3 villages. (R5)
- [ ] 0.7 Confirm named adult testers, approved contributors/organizers, baseline Android devices, support channel, and quota stop thresholds. (R5, R15, R18, R20)
- [x] 0.8 Defer the India real-SMS OTP proof, DLT onboarding, stores, production recovery/SLOs, and critical-alert policy until a budget is approved. (R3, R11, R16, R20)

## 1. Repository and executable foundation

- [ ] 1.1 Create the documented monorepo skeleton without feature placeholders or future commerce modules. (R22)
- [ ] 1.2 Configure pnpm workspaces for mobile/admin/shared tokens/contracts/localization; avoid Nx/Turborepo initially. (R1, R2)
- [ ] 1.3 Create the .NET 10 solution, API composition root, shared-kernel allow-list, and explicit module projects. (R7, R20)
- [ ] 1.4 Add PostgreSQL/Npgsql/EF Core with module schemas, controlled migration command, and local Docker Compose PostgreSQL. (R20)
- [ ] 1.5 Add MinIO-compatible local storage and deterministic provider fakes; use synthetic seed data only. (R3, R10, R19)
- [ ] 1.6 Implement API versioning convention, Problem Details, correlation, validation approach, OpenAPI generation, and health endpoints. (R20)
- [ ] 1.7 Add structured redacted logging, OpenTelemetry-compatible instrumentation, and baseline bounded metrics. (R19, R20)
- [ ] 1.8 Create CI for C#/TypeScript format, lint, type/build, PostgreSQL integration tests, architecture tests, OpenAPI diff/client generation, translations, dependency/secret/container scans. (R2, R20)
- [ ] 1.9 Add validated brand profiles and platform-neutral design tokens using reference defaults. (R1, R18)
- [ ] 1.10 Add Telugu/English ICU localization infrastructure, pseudolocale, missing-key/placeholder checks, and locale formatting. (R2, R18)
- [ ] 1.11 Configure Render Free deployment, static-exported admin bundling, Neon Free PostgreSQL/Object Storage adapter, provider subdomains, soft quotas, and no-payment-method verification. (R10, R20)

## 2. Identity, profile, geography, and authorization

- [ ] 2.1 Implement Firebase configured test-number authentication for allowlisted preview accounts, label it preview-only, validate provider tokens, and keep the production OTP provider boundary. Do not send SMS or enable Blaze billing. (R3, R19)
- [ ] 2.2 Implement provider-subject mapping and the approved provider-token or Villora-session lifecycle, secure refresh/revocation tests, and mobile secure storage. (R3, R19)
- [ ] 2.3 Implement separate stronger staff authentication/recent-auth requirement according to D8. (R3, R7, R21)
- [ ] 2.4 Implement minimal profile and explicit public/private DTOs with privacy defaults. (R4, R19)
- [ ] 2.5 Build versioned geography import/validation and PostgreSQL search for approved data source/localized alternate names. (R5)
- [ ] 2.6 Implement hierarchy browse and village search endpoints with bounded pagination/rate limits. (R5, R20)
- [ ] 2.7 Implement village relationship lifecycle, intent, limits, and selected-village preference. (R6)
- [ ] 2.8 Implement code-defined permissions, scoped role assignments, account/suspension state checks, and reusable policy evaluator. (R7)
- [ ] 2.9 Add authorization matrix integration tests including selected-village manipulation and cross-village/organization denials. (R6, R7)
- [ ] 2.10 Build language-first onboarding, profile, village search/join, membership management, and visible village switcher in Expo Router. (R2, R4–R6, R18)
- [ ] 2.11 Implement account deletion initiation, immediate disable/revocation, status, and approved background policy skeleton. (R19)

## 3. Media and community vertical slice

- [ ] 3.1 Implement media asset states, quotas, signed quarantine grants, finalize idempotency, and private object authorization. (R10)
- [ ] 3.2 Implement worker validation/re-encoding/metadata stripping/thumbnail generation and orphan cleanup with hostile-image tests. (R10, R20)
- [ ] 3.3 Implement post aggregate, category catalogue, create/read/edit/delete, ownership, village scope, moderation state, and cursor indexes. (R8, R9)
- [ ] 3.4 Implement compact village home and feed discriminated-union DTO with priority/recency ordering and payload tests. (R8, R20)
- [ ] 3.5 Implement comments with approved depth, reaction decision, saved posts, share links, and idempotent operations. (R9)
- [ ] 3.6 Implement report creation and private block/unblock before enabling approved-contributor interaction in the preview. (R9, R15)
- [ ] 3.7 Build mobile Home/Community/Post/Create flows with loading/empty/stale/offline/error/pending states and selected-village visibility. (R6, R8, R9, R17, R18)
- [ ] 3.8 Implement SQLite-backed bounded drafts/recent cache partitioned by account/village and low-data image behavior. (R10, R17, R19)
- [ ] 3.9 Verify post flow on baseline low-end Android/weak network and run media, duplicate-write, accessibility, and cross-village tests. (R7–R10, R17, R18, R20)

## 4. Announcements and trust vertical slice

- [ ] 4.1 Implement organizations and organization members with explicit `Demo`/`Preview` presentation; do not collect verification evidence or show a Verified badge. (R14, R19)
- [ ] 4.2 Implement announcement draft, publish, priority, pin, expiry, archive, immutable revision, correction, concurrency, and search. (R11)
- [ ] 4.3 **Funded-pilot deferment:** implement the separate Critical-alert workflow only after D6 is reopened with authority, reliability, policy, and budget approval. (R7, R11, R20)
- [ ] 4.4 Integrate active notices into home/feed and build accessible detail/history/source/correction mobile screens. (R8, R11, R18)
- [ ] 4.5 Add publish/correct idempotency, forged badge/source, expiry, cross-village, immutable-history, and audit tests. (R7, R11, R14, R20)

## 5. Events vertical slice

- [ ] 5.1 Implement event lifecycle, approved creation policy, owner/organization authorization, time zone, venue, accessibility fields, cancel, and cursor queries. (R12)
- [ ] 5.2 Implement private RSVP and aggregate counts without attendee disclosure. (R12, R19)
- [ ] 5.3 **Funded-pilot deferment:** implement reminder preferences and due-reminder scheduling only when always-on/background execution is approved. (R12, R16)
- [ ] 5.4 Build mobile event list/calendar/detail/create/edit/RSVP states with locale and accessibility tests. (R2, R12, R18)
- [ ] 5.5 Test DST/time-zone boundaries, cancelled events, RSVP privacy, and cross-village access. (R7, R12, R16)

## 6. Local directory vertical slice

- [ ] 6.1 Implement category-specific directory records, revision provenance, public-field allow-list, source, and freshness. (R13, R19)
- [ ] 6.2 Implement village/category/search reads and safe contact actions. (R13)
- [ ] 6.3 Implement correction suggestions and scoped curator review/publish/reject with reason/audit. (R7, R13)
- [ ] 6.4 Build mobile directory/category/detail/correction UI with stale/source indicators and accessible call confirmation. (R13, R18)
- [ ] 6.5 Test private-field exclusion, personal-contact policy, stale status, correction concurrency, and cross-village curator denial. (R7, R13, R19)

## 7. Moderation and administration

- [ ] 7.1 Implement case grouping, queue/filter, assignment, reason-coded action, reversal, suspension, and appeal/support-contact state. (R15, R21)
- [ ] 7.2 Ensure report target village is server-derived and case/reporter/audit privacy is enforced. (R15, R19)
- [ ] 7.3 Create accessible Next.js operations shell using the API only, with role/scope context and keyboard navigation. (R18, R21)
- [ ] 7.4 Build policy-specific village activation, scoped assignment, Demo/Preview organization, announcement, and directory screens; defer real verification workflow. (R7, R11, R13, R14, R21)
- [ ] 7.5 Build moderation case/action/reversal/suspension/appeal screens requiring reason, consequence, scope, version, and recent auth where approved. (R15, R21)
- [ ] 7.6 Build redacted cursor-paginated audit views and security-auditor access. (R19–R21)
- [ ] 7.7 Test every admin operation for allowed scope, adjacent/cross-village denial, concurrency, audit emission, reversal, keyboard, and screen reader. (R7, R15, R18, R20, R21)

## 8. Notifications and outbox

- [ ] 8.1 Implement transactional outbox claiming, idempotent handlers, retry classification, terminal state, short retention, and operational metrics; process opportunistically while the free API is awake. (R16, R20)
- [ ] 8.2 Implement in-app notifications, read state, deep-link authorization, expiry, and redacted previews. (R16, R19)
- [ ] 8.3 Implement best-effort Expo-compatible device registration, encrypted token storage/reference, push tickets/receipts, invalidation, and bounded retry while compute is awake; make no delivery guarantee. (R16, R19)
- [ ] 8.4 Implement account/per-village/topic preferences and permission education; do not implement Critical-alert override behavior. (R16)
- [ ] 8.5 Build mobile notification inbox/preferences and accessible permission/error states. (R16, R18)
- [ ] 8.6 Test atomic outbox writes, duplicate handling, backlog recovery, invalid token cleanup, current preferences/event status, lock-screen minimization, and provider outage. (R16, R19, R20)

## 9. Privacy, retention, and operational completion

- [ ] 9.1 Implement approved account deletion/anonymization, retention jobs, backup deletion replay process, and user-visible status. (R19)
- [ ] 9.2 Implement log/trace/audit redaction tests and subprocessor/config inventory. (R19, R20)
- [ ] 9.3 Implement manual encrypted local export/provider snapshot steps, best-effort restore notes, migration authority, and a preview restore exercise; document that no RPO/RTO is promised. (R20)
- [ ] 9.4 Create preview incident notes for test-auth misuse, compromised moderator, malicious image, database loss, quota suspension, push failure, and privacy requests. (R3, R10, R15, R16, R19, R20)
- [ ] 9.5 Add hard/soft quota checks for API, database, object storage, CI/builds, outbox, push, and media; verify no payment method or overage is enabled. (R3, R10, R16, R20)

## 10. Closed-preview release validation

- [ ] 10.1 Complete Telugu and English human review, pseudolocale, dynamic-text, TalkBack/VoiceOver, and keyboard admin checks on agreed baseline devices. (R2, R18)
- [ ] 10.2 Run representative-data performance, feed/search/payload, image, outbox burst, connection-pool, and weak-network tests against approved targets. (R8, R10, R17, R20)
- [ ] 10.3 Complete threat-model update, authorization suite, preview abuse drills, dependency/container scan, and documented security self-review; close critical/high findings in the enabled preview surface. (R3, R7, R10, R11, R15, R19, R20)
- [ ] 10.4 Rehearse preview migration/deploy/forward-fix or redeploy and verify immutable image/config/secrets. (R20)
- [ ] 10.5 Confirm account owner, moderator, directory owner, Telugu reviewer, privacy contact, quota response, and preview incident responsibilities. (R11, R13–R16, R19, R21)
- [ ] 10.6 Direct-distribute Android builds to the named adult cohort, monitor safety/quotas/cold starts, and stop rather than charge when a limit is reached. Do not broaden villages or start Phase 2. (R20, R22)

## Deferred by design

No task is created for Phase 2/3 features. Those features require new Kiro requirements, design, risk review, and tasks after the community MVP demonstrates value and operational readiness.