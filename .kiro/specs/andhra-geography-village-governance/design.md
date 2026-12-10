# Proposed design and workflow review

## Baseline and boundaries

The local workspace, not a fresh clone of `main` (`1d41087`), contains the executable foundation. `services/api/src/Villora.Api/Persistence/VilloraDbContext.cs` scans module assemblies; no domain mappings or migrations were found. `contracts/openapi/villora-v1.json` describes only liveness/readiness. The Phase 0 table list is a design, not a database dump. `apps/mobile/src/data/ContentProvider.tsx` supplies fictional data; the only real API probe is health. `apps/admin` exports a static shell. Do not promote fixture IDs, fake reviews or local demo state into official data. No live database, provider configuration or current test result inferred from source.

Keep the twelve projects enforced by `ModuleBoundaryTests`. Within `Administration`, a `VillageAdministration` feature owns scoped assignment commands and administrative projections, not event state or a generic CRUD bypass. Within each domain define narrow use-case ports (e.g., load membership eligibility, record review). Wire them in `Villora.Api`; module-specific EF mappings in module infrastructure, not domain, and context-backed port implementations at composition boundary. One request scope, one application DbContext, one migration authority; no module references another module or writes its private tables. Use explicit cross-schema projections for staff queues. Write domain change, audit and outbox in the same transaction. Send side effects only after commit, idempotently, while worker is awake. A pending queue is queryable immediately without a notification service.

## Data model (introduced only when used)

Common fields: internal opaque UUID, UTC timestamps, explicit concurrency version for mutable aggregates. Preserve history, no cascading deletion of referenced geography or audit. Uniqueness and FKs are database constraints, not just UI validation.

| Owner / proposed tables | Keys, relationships and constraints |
|---|---|
| Geography: `geo.states`, `districts`, `subdistricts`, `revenue_villages` | Unique official LGD code **within type**; immutable internal ID is the FK target. District → state, mandal → district, village → mandal. Parent/status/name versioned by import revision. Enforce typed parents, source linkage and one current version. Search index `(parent_id, normalized_name, id)` plus code lookup. |
| Geography: `gram_panchayats`, `village_gp_mappings`, names/history | GP is a separately typed local government with source code and type; coverage edge `village_id, gp_id, extent, source_revision, effective_from/to` with unique versioned edge, no uniqueness on GP or village alone. Distinguish unknown effective dates from observed revisions. Preserve local names, locale and alias provenance. No GP → admin role implication. |
| Geography: import batches, source resources, staged rows/errors, revision head | Resource dates, hashes, terms, review and import instant per [import contract](geography-import.md); one published head per scope, locked on promotion. Keep row-level rejection codes and aggregate counts. Bound staging retention separately from published provenance. |
| Administration: village activation/policy | One row per village; separate reference lifecycle from join policy (`closed`, `review`, `openEligible`), posting/submission policy and operational status. New references default unactivated. Owner, moderator coverage, quota checks and audit required for activation. |
| Identity: users, auth identities, invitations, sessions and spent refresh hashes | Unique `(issuer,subject)`; no phone-as-key. First validated invited exchange creates/retrieves atomically. Hashed handles, family, binding, deadlines, revocation and assurance; no OTP storage. Purge expired secrets, preserve restricted redacted security history. Staff/resident identities for the same person must map to one canonical internal actor for self-review checks. |
| Community: profiles, village memberships, membership decisions, user village preference | Unique current `(user_id,village_id)` relationship; immutable status decisions with applicant-safe reason and staff actor. Intent separate from status. One preference per user referencing their active membership (composite FK + transactional policy); clear on leave, suspension or village retirement. No inference of residency. Index pending queue by village/status/requested instant/ID. |
| Administration: `authorization.role_assignments` | Subject, role code, platform or village scope, optional narrower organization scope, `valid_from`, `valid_until`, assigner, reason, revoked time. Check scope columns and interval, prevent duplicate overlapping equivalent active grants; distinct admins in same village allowed. No automatic propagation to successor village. Trust validates organization delegation, no verification records in preview. |
| Community: posts, comments, reactions; Moderation: post reports, cases, blocks, actions | Post belongs to village and author derived on server. Comment inherits parent village. Unique positive reaction per actor/post and private block per actor/target. Reports bind to persisted target village; deduplicate open case, not independent reporters. Moderation removal/reversal appends action and audit; feed index by village/status/time/ID. |
| Media: assets and attachments | Owner + village + purpose, server key, private quarantine/processing/ready/rejected. Only Ready derivatives attach; no public originals or quarantine URLs. Check attachment ownership at transaction time. |
| Events: submissions, revisions, approvals | Submission anchors immutable village and creator; immutable revision includes content fields, organizer/delegate, cover asset, UTC start/end and IANA zone. Decision references exact revision, reviewer, outcome, reason, time; unique final decision per review cycle. Index pending queue by village/status/time. Public revision pointer independent of review state. |
| Announcements: notices and immutable published revisions | Village, publisher, source attribution, current revision, priority, pin/expiry. Corrections append predecessor and reason; no overwrite. Separate aggregate/DTO from resident posts. |
| Audit: records; Notifications: outbox | Actor, scope, action, target, timestamp, correlation, redacted change/reason. Append-only application access and restricted authorized reads. Outbox references aggregate IDs, bounded retries and retention. No public audit feed. |

## Authorization matrix

All grants below assume active account, correct audience and current persisted resource scope. A role name in a request, UI capability, current village preference, or GP coverage is never sufficient. Where ownership and membership matter, require both. Deny by default; ordinary members never query staff queues or bulk membership data.

| Operation | Allowed actor and additional predicates |
|---|---|
| Browse hierarchy / public content | Anonymous or signed-in under D2; published public projection of activated village only for content. No private pending events, reports or member lists. |
| Join / leave / change selection | Invited resident acting on self. Join allowed only under active village policy; switch requires own active relationship. No self-approval of review requests. |
| Decide membership / list residents | Village admin with membership-review permission in target village, fresh staff assurance. Applicability rechecked on write. Applicant sees only own status/reason. |
| Post, comment, react, report, block | Active member with applicable village policy for interaction; owner edits own post/comment. Approved contributor restriction remains in villages without resident posting enabled. Target visibility/suspension/rate limits enforced. Block private to self. |
| Create/submit event | Active resident under resident-submission policy (else assigned organizer); draft owner and target village must match persisted selection at creation. Recheck on submit; switch races fail, never silently move draft. |
| Decide / publish event | Current village admin with review/publish grant respectively, fresh staff assurance. Never creator, submitting actor, or editor of submitted material; check canonical actor across resident/staff identities. Do not edit another person's proposal and approve it. |
| Publish/correct/pin announcement | Village admin with publishing capability or designated scoped publisher; validate current delegation for organization attribution. Moderator alone denied. |
| Handle reports / remove content | Village admin or assigned moderator with action permission in resource village. Reason, audit, reversibility; no cross-village case access. Suspension beyond village requires platform authority. |
| Grant/revoke village admin or publisher | Named platform super admin via separate staff policy, no self-elevation or unchecked delegation. Platform role alone is not authority to author residents' posts or decide own events. |
| Manage village moderators | Village admin may grant/revoke only permitted moderator bundle in same village, no broader lifetime than delegating authority, no self-assignment; re-evaluate delegated grants on loss of authority. |
| Overview, queues, audit | Require separate capability per section. Scope every aggregate/count and row server-side. Village auditor/admin sees permitted village records; platform super admin sees platform audit. Moderator sees only assigned work; no platform or unrestricted resident data. |

## Workflows

```mermaid
flowchart TD
  Auth[Validated invited sign-in] --> Existing{Eligible selected village?}
  Existing -->|Yes| Home[Scoped village home]
  Existing -->|No| Pick[AP • district • mandal • revenue village]
  Pick --> Confirm[Review hierarchy and confirm join]
  Confirm --> Policy{Village join policy}
  Policy -->|Closed| Stop[Explain unavailability]
  Policy -->|Explicitly open and eligible| Active[Active membership]
  Policy -->|Review| Pending[Pending request]
  Pending -->|Scoped reviewer approves| Active
  Pending -->|Reject with reason| Rejected[Own status and support path]
  Active --> Select[Persist selected village after confirmation]
  Select --> Home
```

No location permission. Store wizard progress without credentials; do not commit server preference on an intermediate screen. Parent change clears children and cancels obsolete requests. Block transition when offline; retain input. A rejected applicant sees a safe explanation; explicit reapplication after review, no retry loop. If several memberships exist and none is selected, ask. React Query keys include mode, user, parent/village, locale, cursor. A slow prior-village response must never populate the new village's Home.

```mermaid
stateDiagram-v2
  [*] --> Draft
  Draft --> PendingApproval: submit frozen revision
  PendingApproval --> ChangesRequested: reviewer gives reason
  ChangesRequested --> Draft: owner revises
  PendingApproval --> Rejected: reviewer gives reason
  PendingApproval --> Approved: independent scoped reviewer
  Approved --> Published: explicit authorized publish
  Published --> Completed: ended, authorized command
  Published --> Cancelled: authorized cancel with reason
  Published --> Draft: propose amendment, retain public pointer
```

States apply to the working revision, not a wholesale replacement of public history. Reject ends that cycle; new submission needs a new revision and review. Title, description, category, dates, venue, organizer, image or audience changes are material: leave prior approved public revision visible with its original attribution until replacement is approved and published; use cancellation if it must be withdrawn immediately. Rejection of amendment leaves the old revision intact. No automatic completion or timed push promise. Concurrent review, cancellation or grant revocation is ordered against the event update; stale decisions fail without side effects. Cancellation by owner or scoped admin, completion only after end, cannot revive via stale approval. A resident's submitted draft is never an official notice; a published event means approved village listing, not government endorsement.

## Client integration and rollout

Add explicit Demo and Connected entry paths; extend the current demo-only source type via a discriminated adapter and capability model, retain existing screens/styles and test fixtures. API adapter projects generated DTOs to UI models; never insert synthetic results into a failed live request, pending state, directory or feed. Distinct route/session/cache/storage namespaces, never import fixture identifiers or simulated reactions/drafts into accounts. Localize errors, status, date/time and missing Telugu labels. Unavailable sections are honestly empty or disabled. Provide visible offline/pending and conflict/retry states. Keep keyboard focus, large-text and TalkBack traversals testable.

Web: same-origin authenticated Expo resident and Next static `/admin` use API cookies; keep localhost health-only CORS separate from authenticated routes. Android: shared Expo resident paths, Admin entry from current scoped capabilities; separate staff step-up before opening native admin stack. Expose only authorized sections on both. Use one generated API client, shared typed query/mutation helpers for queue/status/ETag handling; no client transitions as authority. Handle 401 by reauth, 403 by removing inaccessible controls and cached data, 412 by re-reading the revision. Staff queries do not persist in offline cache. No secrets or elevated DB credentials in either client.

## Migration and failure strategy

Use additive migrations owned by `Villora.Api`, installed once by the existing `migrate` command. First create only geography/import persistence. Land-code history and reviewed provenance precede activation; seed no demo rows. Identity/session and membership schemas follow in their own slices, then assignments/audit, then content/decision history. Bring minimal audit, quota and idempotency support forward to the first dependent write. Test on empty PostgreSQL and a previous-schema fixture; inspect unique constraints, FK/index plans, lock duration and import disk high-water mark. Backup/snapshot and encrypted export before an approved migration; never run a live migration as part of startup. Fail closed if mapping, rights, database or quotas unavailable. Roll back a bad import by audited reference-head change, not a database restore over new content. Disable failing capabilities and prefer additive forward-fix; preserve IDs, decisions and memberships on rollback. No simultaneous public launch, schema wipe, paid replacement or infra change.
