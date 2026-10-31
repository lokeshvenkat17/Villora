# Product vision and MVP scope

**Status:** Approved product scope with accepted zero-cost preview profile

## Refined product vision

Villora is a configurable, multilingual community service that helps people maintain a trusted relationship with villages they live in, come from, or care about. It gives each selected village a clear noticeboard, event calendar, community feed, and verified local directory. It must remain understandable on a small screen, usable with assistive technology, and tolerant of weak or intermittent mobile networks.

Villora's promise is:

> Open Villora for one minute and understand what is happening in your selected village, what needs attention, and what useful action you can take.

The product name, logo, theme, legal entity, support details, and store metadata are configurable. Runtime branding can vary by deployment. Mobile package identifiers, signing credentials, deep-link domains, and store listings remain build-time configuration because stores and operating systems bind them to a release.

## Product principles

1. **Community before commerce.** Notices, events, local information, and participation outrank promotional discovery.
2. **Village context is explicit.** Every village-scoped screen shows its context. Switching context must be deliberate and reversible.
3. **Following is not residence.** A user can follow a home village while living elsewhere. Product copy and authorization must not infer residency.
4. **Trust is evidenced.** Verification badges represent an operational verification process with evidence, reviewer, scope, and renewal date.
5. **Safe by default.** Phone numbers and exact addresses are private unless a user or authorized organization deliberately publishes them.
6. **Low data is a product mode.** The app avoids autoplay, resizes images, fetches thumbnails first, and gives users control over full media.
7. **Language is infrastructure.** Telugu and English are the launch translations; layout and content models must support additional Indian scripts without redesign.
8. **Selected village is not authority.** The API independently checks identity, membership, role scope, ownership, and target village.
9. **Operational capacity sets launch scope.** A village should not be activated without moderation and directory ownership.
10. **No monetization in the initial product.** No ads, payments, subscriptions, commissions, premium placement, or paid verification.

## Current delivery profile: zero-cost closed preview

The target Phase 1 MVP below remains the product direction. The currently authorized deployment is a smaller preview constrained to ₹0:

- 1–3 manually curated villages and named adult testers;
- Firebase configured test phone numbers, with no real SMS or public registration;
- approved contributors only for posts and assigned organizers only for events;
- ordinary and Important announcements, but no Critical alerts;
- no real verification badges; organizations are labeled Demo/Preview;
- best-effort in-app/push behavior while free compute is awake, with scheduled event reminders deferred;
- Android APK direct distribution, no app stores, custom domain, or iOS device distribution;
- free services may sleep, cold-start, suspend at quotas, and lose recent data;
- no availability, RPO, or RTO promise.

Security, privacy, authorization, accessibility, localization, and data-minimization requirements are not relaxed. Deferred capabilities must remain visibly unavailable rather than simulated as reliable production features.

## Users and jobs

| User | Main jobs |
|---|---|
| Village resident | Read notices, discover events, discuss local matters, find trusted contacts, publish updates |
| Person living away | Follow a home village, receive selected alerts, join appropriate discussions |
| Community volunteer | Curate information or help moderation only when explicitly assigned |
| Event organizer | Create and maintain events they own; view aggregate RSVP data |
| Verified organization member | Publish or attest notices within assigned village and organization scope |
| Village moderator | Review reports and content, apply documented actions, handle corrections |
| Platform administrator | Manage villages, assignments, policy configuration, suspensions, and audited support actions |

`Event organizer` and `community volunteer` should be capabilities or scoped assignments, not powerful global roles. Ordinary users can organize their own events if village policy permits.

## Phase 1 MVP

### Authentication and onboarding

- Choose Telugu or English before sign-in and change language later.
- Sign in by mobile OTP through a managed verification provider.
- Create a minimal profile: display name, optional photo, language, and privacy settings.
- Search and select state, district, subdistrict (mandal/taluk/tehsil/block), and village.
- Join or follow multiple villages and select one as the current context.
- Explain what membership means and never label a follower as a resident without an explicit, verified process.

### Village home and community feed

- Show urgent and pinned notices before ordinary posts.
- Show upcoming events and recently verified local information.
- List village-scoped text and image posts with category filters and cursor pagination.
- Create, edit, and delete one's own posts within policy limits.
- Comment, react, save, share through the device share sheet, report content, and block users.
- Save drafts locally when offline and retry publication only after explicit user confirmation or a clearly visible queued state.

### Announcements

- General, important, and critical priority levels with strict publishing permissions.
- Draft, publish, pin, expire, correct, archive, and search.
- Verified source, publisher identity, issue time, expiry, contact details, and immutable revision history.
- Corrections remain visibly linked to previous wording.

### Events

- Village event list and detail with local date/time, venue or landmark, organizer, description, accessibility notes, and contact method.
- Create and maintain events according to village policy.
- Going/Interested RSVP, cancellation, and reminder preference.
- No ticketing, payments, private guest lists, or attendee phone-number disclosure.

### Local information

- Curated categories: public institutions, health centres, schools, panchayat, emergency contacts, utilities, and transport.
- Source and last-verified date on each record.
- Tap-to-call/copy where appropriate, with confirmation for emergency calls.
- Users suggest corrections; authorized curators review and publish them.

### Administration and trust

- Create/activate villages, assign scoped roles, verify organizations, and manage directory curators.
- Review reports through cases, apply reason-coded actions, suspend users, and keep append-only audit records.
- Review announcement verification and correction history.
- Provide a basic appeal/contact path for moderation actions.

### Notifications

- In-app inbox and push for selected village notices, event reminders, and critical alerts.
- Per-village and per-topic preferences, quiet behavior, and deep links.
- No promotional notification category.

### Accessibility and weak-network behavior

- Screen-reader labels, logical focus order, 44×44 point minimum targets, visible focus, WCAG 2.2 AA contrast, and dynamic text.
- Plain language and no icon-only critical action.
- Client image resizing/compression, server validation and metadata removal, thumbnail-first display, and no video in MVP.
- Cached recently viewed content and skeleton/loading/error/empty states.
- Bounded retries with clear status. Never show an uncertain write as successful.

## Explicit MVP exclusions

The following are excluded until separately approved:

- Farmer marketplace, artisan products, shops, jobs, services, equipment rental, group buying, property, food ordering, and matchmaking.
- Listings, orders, carts, bookings, payments, subscriptions, commissions, ads, sponsored placement, premium accounts, and revenue features.
- One-to-one chat, group chat, an enquiry inbox, and voice/video calls.
- Polls, lost and found, government-scheme catalogues, business opportunities, and generic service search.
- Voice search, map-first browsing, live location, route tracking, and exact household addresses.
- User-generated video, live streaming, stories, and automatic media downloads.
- Automatic translation of user-generated content. Interface strings are translated; content remains in the author's language in MVP.
- Public desktop/community web app. The web surface is an authenticated operations console.
- Automated moderation decisions that suspend or remove without human review, except deterministic spam/rate-limit blocking.
- Future-phase database tables or generic commerce frameworks.

## Functional requirements summary

Detailed testable requirements live in `.kiro/specs/villora-foundation/requirements.md`. The core functional areas are identity, geography, membership, feed, announcements, events, directory, media, moderation, notifications, administration, privacy, deletion, localization, caching, and offline drafts.

## Non-functional targets

### Zero-cost preview

| Area | Preview posture |
|---|---|
| Availability | No SLO; free compute may sleep or suspend and cold start can approach one minute |
| Performance | Measure and improve warm behavior, but do not promise public latency |
| Authentication | Configured test phone numbers only; no real phone ownership/carrier proof |
| Notifications | In-app and push are best effort while compute is awake; no scheduled reminder guarantee |
| Recovery | Manual encrypted local export and provider snapshot where available; recent data loss is accepted |
| Capacity | 1–3 villages, named testers, database/media soft limits below provider ceilings |
| Accessibility | No critical issue in automated checks and manual TalkBack critical-journey review |
| Security | No open critical/high issue in the preview surface; cross-village and authorization suites pass |
| Moderation | User interaction stays closed until a named moderator owns the preview |

### Funded public-pilot targets

These targets are retained for a later funded pilot and do not describe the free deployment.

| Area | Funded pilot target |
|---|---|
| API availability | 99.5% monthly, excluding announced maintenance |
| Read latency | p95 under 750 ms at the API boundary for cached/list queries under expected pilot load |
| Write latency | p95 under 1.5 s excluding media transfer and external OTP/push delivery |
| App start | Useful cached village home within 3 s on agreed baseline Android device |
| Feed payload | First page metadata and thumbnails under 250 KB where content permits |
| Accessibility | No critical issue in automated checks and manual TalkBack/VoiceOver critical-journey review |
| Reliability | No acknowledged write lost; outbox retries notification side effects |
| Recovery | Daily backups and restore drill before public launch; proposed RPO 24 h and RTO 8 h |
| Security | No open critical/high issue at release; abuse and authorization test suites pass |
| Moderation | Policy and staffing response target agreed before activating a village |

Production availability, RPO, and RTO should increase only when user impact and an explicit budget justify redundancy.

## Product measures without monetization

- Activation: users who select a village and complete a basic profile.
- Weekly usefulness: active users who read a notice, open an event, or use a directory contact.
- Participation: meaningful posts/comments and event RSVPs, excluding suspected spam.
- Trust: verified-directory coverage, report rate, upheld-report rate, correction rate, appeal outcomes, and moderation response time.
- Reliability: crash-free sessions, API success, draft recovery, image transfer size, cache hit usefulness, and notification receipt failures.
- Retention by relationship: resident, native-away, and follower cohorts, if those labels are collected with consent.

Do not use engagement-maximizing dark patterns, forced contacts access, or notification opt-ins as success measures.

## Challenges to unnecessary complexity

1. **Do not launch every reference tile.** Empty commerce and messaging destinations would weaken trust and make the home screen feel unfinished.
2. **Do not build full offline synchronization.** Local drafts and a read cache meet the stated need without conflict resolution across all entities.
3. **Do not use a user-editable dynamic permission builder.** A small code-defined permission catalogue plus scoped assignments is safer and easier to audit.
4. **Do not create a generic listing/content supertype.** Posts, notices, events, and directory entries have different trust and lifecycle rules.
5. **Do not promise nationwide operational coverage at MVP.** Importing village names is technically tractable; verifying notices and handling abuse everywhere is not.
6. **Do not make critical alerts another post category.** They require restricted publishers, expiry, audit, and conservative push behavior.
7. **Do not retain exact phone numbers in ordinary logs or analytics.** Use internal identifiers and redacted or keyed hashes.

## Reference-design adaptation

The supplied green, harvest-orange, warm off-white visual identity remains the default theme. Community content moves above future commerce modules. The MVP bottom navigation should be **Home, Community, Create, Notifications, More**. `Orders`, `Sell/List`, and `Messages` shown in the reference are excluded because their underlying features are future scope. The broad product/service/property search becomes village, post, event, and local-information search only where supported.

The illustrated village hero can be used sparingly as onboarding or an empty-state asset. On the daily home screen, urgent information and upcoming events should consume the prime viewport.