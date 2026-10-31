# Villora foundation requirements

**Status:** Approved  
**Scope:** Phase 1 Community MVP and its foundation. Future commerce and transactional phases are excluded.

#[[file:../../../docs/phase-0/product-and-scope.md]]

Open decisions and controls are listed in `../../../docs/phase-0/decisions-required.md`.

## Definitions

- **Active relationship:** a non-revoked user-to-village membership/follow record.
- **Selected village:** the user's current display/feed preference. It is not proof of access or residence.
- **Scoped role:** a code-defined role assigned for a platform, village, or organization scope and validity period.
- **Verified source:** an organization or authority with an active verification record covering the displayed scope.
- **Critical alert:** the highest announcement priority, restricted beyond ordinary announcement publishing.
- **Ready media:** an uploaded object that passed server-controlled validation and processing.

## Delivery profiles

The requirements define the target Phase 1 MVP. The currently authorized deployment is a closed zero-cost preview. In that preview:

- R3 uses Firebase configured test phone numbers and sends no SMS;
- R4/R6 interactions are limited to allowlisted adult testers;
- R9 posting is limited to approved contributors;
- R11 excludes Critical alerts and real verification badges;
- R12 limits creation to assigned organizers and defers scheduled reminders;
- R16 push is best effort while free compute is awake;
- R20 has no availability, RPO, or RTO commitment;
- app-store distribution and a custom domain are excluded.

These are explicit deferrals, not completed acceptance criteria. Security, authorization, privacy, accessibility, and localization criteria still apply to the preview surface.

## R1. Configurable product identity

**User story:** As a platform operator, I want deployment branding to be configurable so the product is not coupled to the provisional Villora name.

### Acceptance criteria

1. The system shall source product name, logos, color tokens, support contact, and legal links from validated brand configuration.
2. The system shall distinguish runtime branding from build-time mobile identifiers, signing, deep-link domains, icons, and store metadata.
3. The system shall provide accessible text alternatives for brand imagery.
4. The system shall not embed `Villora` or `GramaSetu` as user-facing text outside default/example brand configuration.

## R2. Language and localization

**User story:** As a resident, I want to choose my language before sign-in and change it later.

### Acceptance criteria

1. On first launch, the mobile app shall offer Telugu and English without requiring authentication.
2. When a user changes language, the app shall persist the preference and render all supported interface strings in that language.
3. The localization design shall support additional locales without changing domain schemas or navigation.
4. Dates, times, numbers, plural forms, and dynamic text shall use locale-aware formatting.
5. User-generated content shall preserve its original text and optional language tag; the MVP shall not present unreviewed machine translation as authoritative.
6. CI shall detect missing launch-locale keys and placeholder mismatches.

## R3. Mobile OTP authentication

**User story:** As a user, I want to sign in with my Indian mobile number without managing a password.

### Acceptance criteria

1. The system shall use a managed OTP verification or identity provider and shall not store OTP codes.
2. The system shall normalize and validate phone numbers server-side and initially allow only approved countries.
3. OTP start and verify shall enforce cooldowns, expiry, attempt limits, per-phone/IP/device controls, and spend protections.
4. Authentication responses shall not reveal whether a phone number already has an account.
5. On successful verification, the API shall map the external verified subject to one internal user.
6. Logout, account disablement, deletion, phone change, and suspected compromise shall revoke applicable sessions.
7. The provider flow shall support test numbers or a no-SIM test mode outside production.
8. Privileged staff shall use a stronger approved authentication policy than resident SMS alone.

## R4. Profile and privacy defaults

**User story:** As a user, I want a minimal profile that does not expose my phone or location.

### Acceptance criteria

1. On first sign-in, the app shall collect only required profile fields and explain optional fields.
2. Phone number, exact address, precise location, village relationship list, RSVP identity, reports, and blocks shall be private by default.
3. A user shall be able to change display name, optional photo, locale, and supported visibility settings.
4. APIs shall return public-profile DTOs that exclude private account fields.

## R5. Geography and village selection

**User story:** As a user, I want to find villages by local or official name and understand their hierarchy.

### Acceptance criteria

1. The system shall represent state, district, subdistrict type, and village with stable source identifiers and source version.
2. Users shall be able to browse hierarchy and search village names with localized/alternate names.
3. Search results shall show enough hierarchy to distinguish duplicate village names.
4. Administrators shall be able to mark village operational status without deleting geographic identity.
5. Search shall support Unicode normalization and bounded pagination.

## R6. Multiple village relationships and context

**User story:** As a person connected to several villages, I want to follow them and choose one current context.

### Acceptance criteria

1. A user shall be able to create and end active relationships with multiple villages, subject to abuse limits.
2. A relationship shall capture an approved intent without treating self-declared residence as verified.
3. A user shall be able to select only a village with an active relationship.
4. The mobile app shall visibly identify the current village on village-scoped primary screens.
5. Changing selected village shall update preference and content context but shall not grant a role or permission.

## R7. Server-side authorization and roles

**User story:** As a community member, I want village and administrative powers constrained to the correct people and scope.

### Acceptance criteria

1. Every protected API operation shall derive the actor from validated authentication and load mutable authorization state server-side.
2. The system shall check account/suspension state, resource ownership, resource village, active relationship where required, scoped assignment, and resource state as applicable.
3. Client-selected village, client-supplied owner IDs, hidden UI, or token claims containing mutable roles shall not be sufficient authorization.
4. Role bundles shall be code-defined and assignments shall record scope, validity, assigner, and revocation.
5. Village-scoped roles shall not act outside their village; organization roles shall not act outside their verified organization scope.
6. A moderator shall not automatically receive announcement-publishing or critical-alert permission.
7. Consequential authorization changes shall create an audit event.

## R8. Village home and feed

**User story:** As a user, I want to understand what matters in my selected village quickly.

### Acceptance criteria

1. The home response shall prioritize active critical/important/pinned notices and upcoming events before ordinary posts.
2. The feed shall contain village-scoped summary cards for approved MVP resource types only.
3. Users shall be able to filter by approved type/category and load further items with opaque cursor pagination.
4. Removed, expired, blocked, or inaccessible content shall be filtered according to policy.
5. Feed ordering shall be explainable: priority/pin rules followed by recency, not opaque engagement ranking.
6. The first page shall meet the approved weak-network payload budget under representative data.

## R9. Community posts and interactions

**User story:** As an authorized member, I want to share and discuss village updates safely.

### Acceptance criteria

1. An authorized, non-suspended user shall be able to create a village-scoped text post with optional ready images, category, and language tag.
2. The API shall set author and village from the authenticated operation context and route; it shall reject arbitrary owner, badge, verification, or object-key values.
3. Authors shall be able to edit/delete their own posts within policy; moderators shall use reason-coded moderation actions.
4. Authorized users shall be able to comment, react using the approved reaction model, save privately, report, share through the device, and block another user.
5. List endpoints shall use cursor pagination and stable ordering.
6. Retried create operations with the same idempotency key and request shall not create duplicates.
7. A timeout after a write shall be represented as unknown/pending until reconciled, not falsely successful.

## R10. Media safety

**User story:** As a user on a constrained connection, I want safe, compressed images that do not waste data.

### Acceptance criteria

1. The client shall resize/compress approved image formats before upload and shall show transfer state.
2. The API shall authorize a short-lived upload grant with purpose, size, count, and quota constraints.
3. Uploads shall enter private quarantine and shall not be attachable/public before server-controlled byte/type/dimension validation, metadata stripping, and re-encoding succeed.
4. The system shall reject unapproved formats, SVG, archives, executable content, decompression-limit violations, arbitrary object keys, and user video.
5. The system shall create thumbnails and load them before full images in low-data contexts.
6. Failed and orphaned uploads shall be removed under the approved retention schedule.

## R11. Announcements and corrections

**User story:** As a resident, I want important notices to show source, priority, currency, and corrections.

### Acceptance criteria

1. Authorized publishers shall be able to draft, publish, pin, expire, archive, and search announcements.
2. Announcements shall support approved priority, issue/publication time, expiry, source, contact, publisher, and village fields.
3. Critical alerts shall require the narrower approved permission, mandatory source, mandatory expiry, and audit.
4. The system shall show a verified-source indicator only when an active verification record covers the organization and scope.
5. After publication, a material edit shall create an immutable numbered revision and shall not overwrite prior public wording.
6. Corrections shall display reason, publication time, and relationship to the superseded revision.
7. Expired notices shall leave the primary feed but remain available in authorized history/archive views.

## R12. Events and RSVP

**User story:** As a user, I want to discover and participate in village events.

### Acceptance criteria

1. Authorized users shall be able to create, edit, and cancel events according to the approved event policy.
2. An event shall include village, title, description, organizer, venue/landmark, IANA time zone, start/end, and optional accessibility/contact fields.
3. End time shall be after start time; cancelled/past events shall have clear status.
4. Authenticated users shall be able to set or remove one Going/Interested RSVP.
5. Public responses shall expose aggregate RSVP counts, not attendee identity by default.
6. Users shall be able to schedule/cancel a reminder before the event.
7. Reminder delivery shall respect current event state and notification preferences and tolerate duplicate worker execution.

## R13. Local information directory

**User story:** As a user, I want useful local contacts with visible provenance and freshness.

### Acceptance criteria

1. The directory shall support approved public-institution, health, school, panchayat, emergency, utility, and transport categories.
2. Every published entry shall show source and last-verified date/state.
3. Only fields explicitly approved for public use shall appear, and personal phone numbers shall require the approved consent/verification policy.
4. Users shall be able to suggest a correction without directly changing published data.
5. Scoped curators shall be able to review, approve/revise, or reject suggestions with a reason and audit.
6. Published material changes shall retain revision provenance.
7. Calling an emergency contact shall require a clear user action and confirmation appropriate to platform behavior.

## R14. Organizations and verification

**User story:** As a resident, I want badges and source claims to reflect a real, reviewable verification process.

### Acceptance criteria

1. Administrators shall manage organizations and scoped organization membership.
2. A verification record shall contain subject, scope, evidence reference, reviewer, decision, validity, and revocation/renewal state.
3. Private evidence shall be access-restricted and shall not be served from a public media path.
4. Expired/revoked verification shall remove future verified presentation without rewriting historical audit.
5. Verification actions shall require reason and audit.

## R15. Reporting, blocking, and moderation

**User story:** As a user, I want to report harmful content and stop seeing blocked users; as a moderator, I need a scoped, accountable workflow.

### Acceptance criteria

1. Authenticated users shall be able to report supported resource types with category and optional details.
2. The API shall derive target village from the resource and shall not trust the reporter's village claim.
3. Related reports may be grouped into a case without exposing reporter identity to other users.
4. Scoped moderators shall be able to review only cases in their scope and apply only allowed reason-coded actions.
5. Hide/remove/warn/suspend/restore/reverse actions shall record actor, target, scope, rationale, timestamp, and audit event.
6. Users shall be able to block/unblock privately; blocking shall not imply platform-wide removal.
7. Affected users shall have the approved appeal or support-contact path.
8. Platform administrators shall not need direct database access for ordinary moderation operations.

## R16. Notifications

**User story:** As a user, I want timely village notices and event reminders without unwanted promotional messages.

### Acceptance criteria

1. The system shall provide a durable in-app inbox and optional Expo-compatible push delivery.
2. Users shall control supported topic/channel preferences per account and, where approved, per village.
3. Notifications shall deep-link to an authorized resource and shall not expose sensitive content on a lock screen by default.
4. Outbox state and domain change shall commit atomically before asynchronous delivery.
5. Delivery shall record attempts/receipts, stop invalid device tokens, retry transient failures with bounds, and tolerate duplicates.
6. The system shall not define a promotional/advertising notification category in Phase 1.
7. Critical-alert override behavior, if any, shall follow the approved explicit policy and platform permissions.

## R17. Offline and low-data behavior

**User story:** As a user with an unreliable connection, I want useful cached information and recoverable drafts.

### Acceptance criteria

1. The mobile app shall store local post drafts and preserve them across restart until sent/deleted under a bounded quota.
2. Draft publication shall show pending/failed/sent state and use idempotency to prevent duplicate posts.
3. The app shall cache a bounded set of recently viewed content and show its freshness when offline/stale.
4. Low-data mode shall suppress automatic full-image loading and use thumbnails/text first.
5. Network retries shall be bounded, honor retry guidance, and never silently repeat non-idempotent writes.
6. The system shall not attempt full bidirectional offline synchronization in Phase 1.

## R18. Accessibility

**User story:** As a person using assistive technology or larger text, I want all critical journeys to remain operable and understandable.

### Acceptance criteria

1. Interactive controls shall have accessible names, roles, states, and at least 44×44 point targets.
2. Text/background and non-text contrast shall meet approved WCAG 2.2 AA criteria.
3. Critical journeys shall work with TalkBack, VoiceOver, and keyboard-only admin navigation.
4. Dynamic text up to the approved test scale shall not hide content or actions.
5. Focus shall move predictably after route, modal, sheet, error, and asynchronous state changes.
6. Color/icon alone shall not convey critical meaning.
7. OTP timers, loading, upload, draft, error, and success states shall be announced without repeatedly interrupting users.
8. Telugu glyph shaping, wrapping, and truncation shall pass human review on baseline devices.

## R19. Privacy, deletion, and retention

**User story:** As a user, I want control over my information and the ability to delete my account.

### Acceptance criteria

1. The system shall collect only approved fields and state purpose/visibility at collection.
2. Secrets, OTPs, full phone numbers, access/refresh tokens, push tokens, signed URLs, private evidence, and unnecessary full IPs shall not appear in normal logs or analytics.
3. Account deletion shall immediately disable access, revoke sessions/devices, stop notifications, and start documented deletion/anonymization.
4. Backup copies shall age out under the approved retention and shall not be restored into active service without reapplying deletion records.
5. Safety/legal retention exceptions shall be documented, access-restricted, purpose-limited, and time-bounded.
6. Users shall be able to view/change notification, profile visibility, blocks, and account deletion settings.
7. Providers and subprocessors shall be inventoried with retention and deletion behavior before production use.

## R20. API, reliability, and operations

**User story:** As an operator and client developer, I want a predictable, observable, recoverable service.

### Acceptance criteria

1. The API shall publish OpenAPI and use explicit DTOs, opaque IDs, RFC 3339 times, cursor pagination, and RFC 9457 Problem Details with stable codes.
2. CI shall detect unapproved breaking API changes and regenerate/compile the TypeScript client.
3. The service shall emit structured redacted logs, traces, and bounded-cardinality metrics with correlation IDs.
4. Liveness and readiness endpoints shall distinguish process failure from required dependency/configuration readiness.
5. Database migrations shall be source-controlled, tested against PostgreSQL, backed up, and run as a controlled release step.
6. The pilot shall meet approved availability, latency, payload, RPO, and RTO targets and complete a restore drill before public launch.
7. Administrative/security actions shall produce append-only audit events.
8. Production credentials shall come from managed secret configuration and never from source/mobile bundles/logs.

## R21. Administration

**User story:** As an authorized operator, I want to run villages safely without a universal CRUD interface.

### Acceptance criteria

1. The admin app shall use the same authorized API and shall not connect directly to PostgreSQL.
2. Operators shall manage village activation, scoped assignments, organizations, verification, directory, announcements, reports, suspensions, appeals, and audit through policy-specific screens.
3. UI navigation shall reflect role scope, while API policy remains authoritative.
4. Consequential writes shall require reason and, where approved, recent strong authentication and concurrency version.
5. Admin critical flows shall be keyboard and screen-reader operable.

## R22. Scope exclusions

1. Phase 1 shall not include marketplaces, local business listings, jobs/services listings, equipment rental, property, food ordering, group buying, matchmaking, listing enquiries, orders, payments, subscriptions, commissions, ads, sponsored placement, or premium accounts.
2. Phase 1 shall not include direct/group messaging, video, live streaming, voice search, map tracking, polls, lost and found, or a general government-scheme catalogue unless a new approved requirement changes scope.
3. The database and API shall not create speculative generic commerce tables/contracts.
4. The home/navigation shall not display nonfunctional commerce, order, sell/list, or messaging destinations by default.