# Phase-wise roadmap

**Status:** Approved roadmap with accepted zero-cost preview profile  
**Estimation basis:** Person-weeks of focused engineering/product/design effort, not calendar commitments. Ranges exclude procurement, legal review, translation turnaround, app-store review, and moderator hiring. Parallel delivery depends on team size.

## Gate 0: foundation approval — complete

**Outcome:** The product owner approved Phase 0, ADRs 0001–0007, the zero-cost preview boundary, and owner assignments on 31 October 2026.

Completed planning decisions:

- Preview decisions D1–D24 are recorded, with production-only capabilities explicitly deferred.
- The product owner owns the GitHub, Render, Neon, Firebase, and Expo accounts.
- The product owner serves as preview moderator, content owner, support contact, directory owner, and Telugu reviewer.
- ADR 0007 prohibits payment methods, paid plans, metered overage, real SMS, purchased domains, and app-store publication without new approval.

Implementation-readiness work still precedes the affected slices:

- validate official codes/sources for the 1–3 seeded villages;
- select named adult testers and approved contributors/organizers;
- identify baseline Android devices and configure quota stop thresholds;
- configure the preview support channel.

Real-SMS OTP proof, app stores, Critical alerts, guaranteed reminders, production recovery targets, and national geography import remain deferred until a budget is approved.

Phase 1 implementation may begin only when explicitly requested; approval did not start implementation or create provider accounts.

## Phase 1A: repository and executable foundation

**Indicative effort:** 2–3 person-weeks  
**Dependencies:** Gate 0 architecture and zero-cost provider account ownership

- Monorepo skeleton for Expo, Next.js, .NET solution, contracts, Docker Compose, and docs.
- Brand/design tokens and Telugu/English localization infrastructure.
- API composition root, module boundaries, PostgreSQL, migrations, OpenAPI, Problem Details.
- Structured logging, health checks, correlation IDs, basic rate limiting.
- CI for build, lint, tests, contract diff, secrets/dependencies, and container scan.
- Local MinIO/PostgreSQL and provider fakes.

**Exit:** One minimal authenticated/health contract can run locally and in staging with no product feature pretending to be complete.

## Phase 1B: identity, profile, geography, and village context

**Indicative effort:** 3–5 person-weeks  
**Dependencies:** Firebase test-number setup and manually sourced preview villages

- Language-first onboarding and Firebase configured test-number authentication, visibly labeled as preview-only.
- Internal user mapping/session behavior, secure storage, logout/revocation.
- Minimal profile and privacy defaults.
- Geography import/search with alternate names.
- Multiple memberships/follows and selected-village switching.
- Account status, base authorization evaluator, scoped role assignments.
- Account deletion initiation.

**Exit:** A user can securely sign in, find/follow multiple villages, select one, and cannot use context switching to cross authorization boundaries.

## Phase 1C: community feed and media

**Indicative effort:** 4–6 person-weeks  
**Dependencies:** 1B authorization and village context

- Posts, categories, cursor feed, details, edit/delete.
- Image grant, quarantine, validation/re-encoding, thumbnails, attachment.
- Comments, reactions, saves, share links/sheet.
- Offline local drafts, explicit pending states, recent cache, low-data mode.
- Reports and blocks sufficient before enabling approved-contributor preview interactions.

**Exit:** A village-scoped community loop works on the baseline device/network and passes cross-village/media abuse tests.

## Phase 1D: announcements and trust

**Indicative effort:** 3–4 person-weeks  
**Dependencies:** role scopes, organization verification policy

- Announcement draft/publish/priority/expiry/pin/archive.
- Immutable revisions and visible corrections.
- Demo/Preview organization attribution without a real verification badge.
- Critical-alert publication and push are deferred until funded production readiness.
- Home priority placement and search/history.

**Exit:** Authorized publishers can issue and correct notices; ordinary members cannot forge source, priority, or village scope.

## Phase 1E: events; reminders deferred in preview

**Indicative effort:** 2–3 person-weeks for preview events  
**Dependencies:** event policy

- Event create/edit/cancel for assigned organizers, list/calendar/detail.
- Venue/landmark, organizer, local time, accessibility notes.
- Going/Interested RSVP with private attendees.
- Preserve reminder/outbox contracts, but do not enable scheduled delivery on sleeping free compute.

**Exit:** Named organizers and testers can validate event discovery and RSVP. Dependable reminders remain an explicit funded-pilot task.

## Phase 1F: local directory

**Indicative effort:** 2–4 person-weeks  
**Dependencies:** source/public-contact policy, curator assignment

- Category directory and search.
- Source and last-verified display.
- Curator create/revise/publish.
- User correction suggestions and review queue.
- Phone/contact privacy checks and stale-data workflow.

**Exit:** Pilot villages have an owned, sourced directory and a correction loop.

## Phase 1G: moderation and admin console

**Indicative effort:** 4–6 person-weeks  
**Dependencies:** product modules expose moderation contracts

- Accessible Next.js sign-in and role-aware operations shell.
- Village activation, scoped assignments, organization verification.
- Report/case queues, reason-coded actions, reversal, suspension, appeals/contact path.
- Announcement and directory operational screens.
- Append-only audit views and sensitive-action reauthentication.

Start minimal moderator tooling with Phase 1C rather than postponing all admin work. This milestone completes the broader console.

**Exit:** The pilot can be operated without database access or ad hoc scripts.

## Phase 1H: zero-cost preview hardening

**Indicative effort:** 2–4 person-weeks  
**Dependencies:** preview feature slices

- In-app notifications and best-effort Expo push while the API is awake; no delivery guarantee.
- Opportunistic outbox processing, quota dashboards, cleanup, and visible terminal failures.
- Full Telugu/English review and representative-device accessibility pass.
- Warm/cold-start, payload, quota, and weak-network measurement.
- Manual encrypted export, migration rehearsal, incident notes, privacy/deletion verification.
- Security review and moderator briefing for the closed tester group.
- Render Free + Neon Free + Firebase test-number + Expo Free deployment with no payment methods.

**Exit:** The closed preview satisfies its security/accessibility criteria and visibly communicates cold-start, test-authentication, best-effort delivery, and data-loss limitations.

## Closed-preview stabilization

**Indicative effort:** 2–4 person-weeks after named testers begin

- Observe delivery, crash, cache, search, moderation, notification, and directory correction data.
- Fix reliability/accessibility/trust failures before adding modules.
- Interview residents, people living away, moderators, and verified organizations.
- Confirm whether reactions, event creation policy, notification defaults, and village relationships match real use.
- Review fixed and OTP cost per monthly active user.

## Phase 2: local livelihoods, separately specified

Do not begin until the community core has sustained usefulness, moderation capacity, and a separately approved requirements/design cycle.

Potential scope from the brief:

- farmer marketplace;
- local businesses and artisan listings;
- jobs and services;
- equipment rentals;
- enquiry-based interactions.

Before design, decide listing liability, fraud controls, prohibited goods/services, contact privacy, dispute boundaries, data retention, and whether there are payments. Current direction excludes transactions and monetization. Do not reuse community posts as listings merely to ship faster.

## Phase 3: specialized and transactional services, separately specified

Potential scope:

- property listings;
- food ordering;
- group buying;
- specialized services.

These introduce material identity, safety, consumer-law, location, fulfilment, and possibly payment obligations. Marriage matchmaking from the reference should require an independent safety, consent, age, privacy, legal, and moderation assessment before it is even accepted into Phase 3 scope.

## Overall effort signal

Phase 1 is roughly **23–37 person-weeks** before external/legal/translation/store delays. A two-engineer team cannot safely deliver the whole scope in a few calendar weeks. If calendar speed is the priority, reduce the first pilot to:

1. identity/village context;
2. announcements;
3. read-focused events;
4. curated directory;
5. minimal posts/comments/reports;
6. basic moderator console;
7. push for important notices.

Defer public event creation, multiple reaction types, advanced saved-content views, rich feed composition, and broad administration until pilot evidence. This preserves the core idea better than shipping all modules shallowly.

## Delivery discipline for each slice

1. Confirm user and moderator acceptance criteria.
2. Threat-model the slice and identify sensitive data.
3. Approve API/data/UI design.
4. Implement the smallest vertical path.
5. Run unit, PostgreSQL integration, contract, UI, authorization, and accessibility checks.
6. Test weak-network/error behavior.
7. Update docs, runbook, schema/API baseline, and task status.
8. Release to staging/pilot cohort and observe before expansion.