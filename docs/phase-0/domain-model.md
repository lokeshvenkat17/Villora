# Core domain and PostgreSQL model

**Status:** Approved for implementation under the zero-cost preview profile  
**Notation:** Table and column names are conceptual. Exact EF mappings and migrations follow approval.

## Zero-cost preview profile

The model remains capable of the target MVP, but the preview does not activate Critical alerts, real verification records/badges, or scheduled event reminders. Seeded organizations use Demo/Preview labels. Create deferred tables only with the slice that uses them; do not create empty `verification_records` or `event_reminders` tables in the preview merely because they appear below.

## Modeling rules

- A village is a durable reference entity, not a free-text tag.
- A user's selected village is a preference constrained to an active membership/follow relationship. It grants no permission by itself.
- Administrative roles are assignments with scope and validity, not booleans on a user row.
- Posts, announcements, events, and directory entries remain separate aggregates because their lifecycle, trust, correction, and authorization rules differ.
- Verification is a process record with reviewer/evidence/expiry, not a badge flag.
- Published announcement revisions and audit events are immutable.
- Future commerce, jobs, property, food, matchmaking, messaging, and payment tables do not exist in Phase 1.

## Bounded aggregates

### Identity

- **User**: internal account, lifecycle status, selected village preference, locale, timestamps.
- **AuthIdentity**: provider issuer and immutable provider subject mapped to one user.
- **Session**: only if Villora issues refresh sessions; tracks rotation and revocation without storing plaintext tokens.
- **AccountDeletionRequest**: request, cooling/verification state, completion, and retention exceptions.

A phone number authenticates an account but is not a public username and does not prove residence. If Villora must retain the number, store encrypted E.164 plus a keyed lookup hash. Never store OTP values.

### Geography and membership

- **State**, **District**, **Subdistrict**, **Village**: official-code-backed hierarchy with lifecycle/source metadata.
- **PlaceName**: localized and alternate searchable names.
- **VillageMembership**: user-to-village relationship, intent, state, and timestamps.
- **VillageActivation**: operational status, languages, moderation readiness, and directory owner.

Proposed membership intents: `ResidentSelfDeclared`, `NativeAway`, `Follower`, and `Other`. These are private or visibility-controlled profile attributes, not authorization evidence. Avoid a `ResidentVerified` state until there is a lawful, operational verification process.

### Community

- **Profile**: display name, photo asset, public bio if approved, visibility settings.
- **Post**: village, author, category, text, language tag, status, timestamps, moderation state.
- **Comment**: post, author, text, status, timestamps. MVP should use a flat list or one reply level.
- **Reaction**: unique user/post/type relation.
- **SavedPost**: private user bookmark.

### Announcements

- **Announcement**: stable identity, village, current revision, lifecycle state, priority, pin/expiry, publisher and verification attribution.
- **AnnouncementRevision**: immutable published title/body/source/contact/effective details, correction reason, predecessor, author, and publication time.

Draft edits may be mutable. Once published, changing public meaning creates a new revision. Expiry removes prominence, not history.

### Events

- **Event**: village, owner/organization, title, description, local venue/landmark, IANA time zone, start/end instants, accessibility notes, capacity if used, status.
- **EventRsvp**: user and status (`Going`, `Interested`) with private timestamps.
- **EventReminder**: user preference and next delivery time.

The public RSVP count is aggregate. Attendee identity is not public by default.

### Directory and trust

- **DirectoryEntry**: village, category, public name, public contact fields, source, verification date, status, optional linked organization.
- **DirectoryRevision**: reviewed public changes and provenance.
- **CorrectionSuggestion**: proposed changes, explanation, submitter, review result.
- **Organization**: identity, type, public details, status.
- **OrganizationMember**: user relationship and organization-scoped role.
- **VerificationRecord**: subject, scope, evidence reference, verifier, decision, validity dates, and revocation reason.

Private evidence must not be placed in a public media bucket.

### Moderation and authorization

- **RoleAssignment**: user, code-defined role, scope type/ID, validity, assigner.
- **Report**: reporter, target resource, category, description, safety metadata, status.
- **ModerationCase**: deduplicated target investigation and assigned scope.
- **ModerationAction**: reason-coded outcome such as no action, limit, hide, remove, warn, suspend, restore.
- **UserBlock**: private blocker-to-blocked relation.
- **Suspension**: account or village scope, reason, start/end, actor.
- **Appeal**: action challenged, statement, reviewer, outcome.

### Media, notifications, and audit

- **MediaAsset**: owner, purpose, quarantine/final key, actual MIME/size/dimensions/hash, processing state, retention state.
- **MediaAttachment**: asset attached to an authorized resource with order and accessibility description.
- **PushDevice**: user, Expo/native token reference, platform, app build, last seen, invalidation.
- **NotificationPreference**: user, optional village, topic, channel, setting.
- **Notification**: durable in-app item, actor/resource reference, read time, non-sensitive preview.
- **NotificationDelivery**: channel attempt and provider result without full message payload.
- **OutboxMessage**: committed domain side effect awaiting processing.
- **AuditEvent**: append-only administrative/security event with redacted change metadata.

## Role and permission model

Permissions are constants in source control. Database rows assign approved role bundles to a scope.

| Role/capability | Scope | Representative permissions |
|---|---|---|
| Member | User plus active village relationship | Read active village content, post/comment if village policy allows, RSVP, save, report, suggest corrections |
| Event owner | Owned event | Edit/cancel own event, view aggregate RSVP counts |
| Organization publisher | Organization + one or more villages | Publish organization content allowed by verification scope |
| Directory curator | Village | Review suggestions and update directory records |
| Announcement publisher | Village | Draft and publish general/important notices |
| Critical alert publisher | Village | Publish critical alerts; separate restricted assignment |
| Moderator | Village | Review scoped reports, hide/remove content, warn users, recommend or apply scoped suspension per policy |
| Village administrator | Village | Assign approved village roles, activate settings, oversee verification within limits |
| Platform administrator | Platform | Manage villages and platform assignments; audited support access |
| Security auditor | Platform/read-only | Read security audit views without ordinary content-edit rights |

A moderator is not automatically an announcement publisher. A village administrator cannot grant platform scope. Platform administration should not silently impersonate users.

## PostgreSQL schemas and tables

### `identity`

- `users(id, status, locale, selected_village_id, created_at, disabled_at, deletion_state)`
- `auth_identities(id, user_id, issuer, subject, phone_hash?, phone_ciphertext?, last_verified_at)`
- `sessions(id, user_id, token_family_hash, created_at, expires_at, revoked_at, rotated_from_id)` if app-issued
- `account_deletion_requests(id, user_id, requested_at, scheduled_at, completed_at, status)`

Constraints: unique `(issuer, subject)`; unique active phone hash where used; selected village is validated server-side against active membership.

### `geo`

- `states(id, official_code, status, source_version)`
- `districts(id, state_id, official_code, status, source_version)`
- `subdistricts(id, district_id, official_code, kind, status, source_version)`
- `villages(id, subdistrict_id, official_code, local_body_code?, status, source_version)`
- `place_names(id, entity_type, entity_id, locale, name, normalized_name, is_primary)`

Indexes: official codes; hierarchy foreign keys; trigram/index strategy on normalized names; locale plus parent scope.

### `community`

- `profiles(user_id, display_name, photo_asset_id?, bio?, visibility, updated_at)`
- `village_memberships(id, user_id, village_id, intent, status, joined_at, left_at)`
- `posts(id, village_id, author_user_id, category, body, language, status, created_at, edited_at, version)`
- `comments(id, post_id, author_user_id, parent_comment_id?, body, status, created_at, edited_at)`
- `reactions(user_id, post_id, type, created_at)`
- `saved_posts(user_id, post_id, created_at)`

Constraints: one active membership per user/village; one reaction of each allowed type; one save per user/post. Index feed on `(village_id, status, created_at desc, id desc)` and comments on `(post_id, status, created_at, id)`.

### `announcements`

- `announcements(id, village_id, publisher_user_id, organization_id?, status, priority, current_revision_id?, pinned_until?, expires_at?, published_at?, version)`
- `announcement_revisions(id, announcement_id, revision_number, title, body, language, source_label, contact_text?, correction_reason?, supersedes_revision_id?, authored_by, published_by, published_at)`

Constraints: unique `(announcement_id, revision_number)`; critical priority requires authorized publisher in application policy; expiry after publication when set; at most one current revision.

### `events`

- `events(id, village_id, owner_user_id, organization_id?, title, description, language, venue_name, location_note?, time_zone, starts_at, ends_at, accessibility_notes?, status, created_at, version)`
- `event_rsvps(event_id, user_id, status, updated_at)`
- `event_reminders(event_id, user_id, remind_at, status)`

Constraints: end after start; one RSVP/reminder per user/event; reminders before event and within retention window.

### `directory`

- `entries(id, village_id, organization_id?, category, status, current_revision_id?, last_verified_at?, verified_by?, created_at, version)`
- `entry_revisions(id, entry_id, revision_number, public_name, public_phone?, address_or_landmark?, hours?, details_jsonb, source_label, source_url?, published_by, published_at)`
- `correction_suggestions(id, entry_id, submitted_by, proposed_changes_jsonb, explanation, status, reviewed_by?, reviewed_at?, decision_reason?)`

Use constrained JSON only for category-specific display fields after defining a schema per category. Do not hide core searchable/security fields in JSON.

### `trust`

- `organizations(id, name, type, status, created_at)`
- `organization_members(id, organization_id, user_id, role, status, valid_until?)`
- `verification_records(id, subject_type, subject_id, village_id?, status, evidence_key_private?, evidence_summary, reviewed_by, reviewed_at, valid_from, valid_until?, revoked_at?, reason)`

### `authorization`

- `role_assignments(id, user_id, role_code, scope_type, village_id?, organization_id?, valid_from, valid_until?, assigned_by, revoked_at?)`

Use check constraints so scope columns match `scope_type`. Role codes are validated against the code catalogue.

### `moderation`

- `reports(id, reporter_user_id, target_type, target_id, target_village_id, category, details, status, created_at)`
- `cases(id, target_type, target_id, village_id, status, assigned_to?, opened_at, resolved_at?)`
- `case_reports(case_id, report_id)`
- `actions(id, case_id, action_type, reason_code, rationale, actor_user_id, created_at, expires_at?, reverses_action_id?)`
- `suspensions(id, user_id, village_id?, reason_code, starts_at, ends_at?, actor_user_id, revoked_at?)`
- `user_blocks(blocker_user_id, blocked_user_id, created_at)`
- `appeals(id, action_id, appellant_user_id, statement, status, reviewed_by?, decision_reason?, created_at, decided_at?)`

Generic target references trade database foreign keys for one moderation workflow. Persist target village and an immutable minimal target snapshot, validate resource existence on creation, and never cascade-delete reports/cases.

### `media`

- `assets(id, owner_user_id, purpose, state, quarantine_key, final_key?, declared_mime, actual_mime?, declared_bytes, actual_bytes?, width?, height?, sha256?, created_at, ready_at?, deleted_at?)`
- `attachments(id, asset_id, resource_type, resource_id, sort_order, accessibility_text?)`

Object keys are generated server-side. Bucket/key values never come directly from a client finalize request.

### `notifications`

- `preferences(id, user_id, village_id?, topic, push_enabled, in_app_enabled, quiet_start?, quiet_end?, time_zone, updated_at)`
- `devices(id, user_id, token_ciphertext_or_reference, platform, app_id, app_version, last_seen_at, invalidated_at?)`
- `notifications(id, user_id, type, village_id?, resource_type?, resource_id?, title_key_or_text, body_key_or_text, created_at, read_at?, expires_at?)`
- `deliveries(id, notification_id, device_id, status, provider_message_id?, attempt_count, last_attempt_at?, failure_code?)`
- `outbox(id, event_type, aggregate_type, aggregate_id, payload_jsonb, occurred_at, available_at, attempt_count, locked_until?, processed_at?, last_error_code?)`

Outbox payloads contain IDs and non-sensitive event data, not full private profiles or phone numbers.

### `audit`

- `events(id, occurred_at, actor_user_id?, actor_kind, effective_scope, action, target_type, target_id?, village_id?, reason_code?, correlation_id, ip_prefix_or_hash?, user_agent_class?, changes_redacted_jsonb)`

Partition only when volume requires it. Restrict application access to insert and audited queries; no ordinary update/delete path.

## Relationship overview

```mermaid
erDiagram
    USER ||--o{ AUTH_IDENTITY : has
    USER ||--o{ VILLAGE_MEMBERSHIP : follows
    VILLAGE ||--o{ VILLAGE_MEMBERSHIP : contains
    STATE ||--o{ DISTRICT : contains
    DISTRICT ||--o{ SUBDISTRICT : contains
    SUBDISTRICT ||--o{ VILLAGE : contains
    USER ||--o{ POST : authors
    VILLAGE ||--o{ POST : scopes
    POST ||--o{ COMMENT : has
    POST ||--o{ REACTION : receives
    ANNOUNCEMENT ||--|{ ANNOUNCEMENT_REVISION : publishes
    VILLAGE ||--o{ ANNOUNCEMENT : scopes
    VILLAGE ||--o{ EVENT : hosts
    EVENT ||--o{ EVENT_RSVP : receives
    VILLAGE ||--o{ DIRECTORY_ENTRY : describes
    DIRECTORY_ENTRY ||--|{ DIRECTORY_REVISION : publishes
    ORGANIZATION ||--o{ ORGANIZATION_MEMBER : has
    USER ||--o{ ROLE_ASSIGNMENT : receives
    REPORT }o--|| USER : submitted_by
    MODERATION_CASE ||--o{ MODERATION_ACTION : records
    USER ||--o{ NOTIFICATION : receives
    MEDIA_ASSET ||--o{ MEDIA_ATTACHMENT : attaches
```

## Invariants requiring server-side policy

1. Selected village must be an active relationship but is never sufficient authorization.
2. A village-scoped assignment cannot act on another village.
3. A blocked user's content is suppressed for the blocker without promising removal for others.
4. Only authorized, currently scoped publishers can publish announcements; critical alerts require the narrower permission.
5. Verified-source display requires an active verification record covering the organization and village/scope.
6. A published announcement's public meaning changes only through a revision.
7. Directory corrections do not alter public data until approved.
8. Users cannot report, react to, save, or RSVP against nonexistent/inaccessible targets.
9. Suspended users cannot create content even if a stale client token exists.
10. Media cannot attach until processing reaches `Ready`, and ownership/purpose must match the resource.
11. Notification preferences are checked when delivery is created, except legally/operationally approved critical behavior.
12. Moderator and administrator actions always require actor, scope, reason, and audit event.

## Deletion and retention proposal

Final periods require legal and operational approval.

| Data | Proposed behavior |
|---|---|
| OTP codes | Never stored by Villora |
| Provider request IDs | 30–90 days for abuse/support, no message body |
| Active profile/content | Until user deletes or policy removes |
| Offline drafts | Device-local until sent/deleted; user controls cleanup |
| Deleted user public posts | Delete or pseudonymize based on product decision; comments may need thread-preserving tombstone |
| Security/audit records | 12–24 months, redacted and access-restricted |
| Reports/cases | 12–24 months after closure, longer only for documented safety/legal need |
| Push tokens | Delete on logout/account deletion or provider invalidation |
| Quarantined failed uploads | Automatically delete within 24–72 hours |
| Processed unattached uploads | Delete within 24 hours |
| Backups | 7–35 day rolling window; deletion propagates as backups expire |
| Verification evidence | Validity period plus defined appeal/audit window, then purge |

An account deletion should make the account inaccessible immediately, revoke sessions/devices, stop notifications, remove private profile fields, and enqueue deletion/anonymization. Audit records must not preserve unnecessary profile or phone data.