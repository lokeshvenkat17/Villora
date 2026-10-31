# API contract outline

**Status:** Approved contract outline for the zero-cost preview. The code-generated OpenAPI document will become authoritative during implementation.

## Zero-cost preview profile

The contract describes the target MVP. The deployed preview uses the external-token exchange path with Firebase configured test phone numbers. It does not expose server-orchestrated real-SMS endpoints, Critical-alert operations, real verification-badge operations, or scheduled reminder endpoints. Those contracts become active only after their funded requirements are approved.

## Contract principles

- Base path: `/api/v1`.
- JSON uses camelCase and UTF-8.
- Timestamps are RFC 3339 UTC instants. Events also carry an IANA time-zone ID.
- Resource IDs are opaque UUID strings.
- Clients send `Accept-Language`; user locale remains an account preference.
- Village context appears explicitly in resource paths or query parameters. No `X-Selected-Village` value grants access.
- Request/response DTOs are versioned contracts, not persistence entities.
- OpenAPI is generated in CI, linted, diffed, and used to generate the TypeScript client.
- Breaking changes require a new major API path or an approved migration/deprecation plan.

## Authentication

The final endpoint shape depends on the approved provider model.

### Server-orchestrated OTP

```http
POST /api/v1/auth/otp/challenges
POST /api/v1/auth/otp/challenges/{challengeId}/verify
POST /api/v1/auth/sessions/refresh
DELETE /api/v1/auth/sessions/current
DELETE /api/v1/auth/sessions
```

Start request:

```json
{
  "phoneNumber": "+91…",
  "locale": "te-IN"
}
```

Accepted response is generic:

```json
{
  "challengeId": "opaque-id",
  "expiresAt": "2026-10-31T10:05:00Z",
  "resendAfter": "2026-10-31T10:01:00Z"
}
```

### Provider-issued identity token

```http
POST /api/v1/auth/external/exchange
DELETE /api/v1/auth/sessions/current
```

The API validates the external token and returns/establishes the Villora application context. If the client continues using the external access token directly, `/exchange` may become `/me/bootstrap`; do not implement both models.

## Current user, profile, and memberships

```http
GET    /api/v1/me
PATCH  /api/v1/me/profile
PATCH  /api/v1/me/preferences
GET    /api/v1/me/villages
POST   /api/v1/me/villages
PATCH  /api/v1/me/villages/{villageId}
DELETE /api/v1/me/villages/{villageId}
PUT    /api/v1/me/selected-village
GET    /api/v1/me/saved-posts
GET    /api/v1/me/blocked-users
PUT    /api/v1/me/blocked-users/{userId}
DELETE /api/v1/me/blocked-users/{userId}
POST   /api/v1/me/account-deletion
GET    /api/v1/me/account-deletion
```

`PUT /me/selected-village` verifies an active membership/follow relation and changes only a preference. Protected resource endpoints still authorize independently.

## Geography and village discovery

```http
GET /api/v1/geography/states
GET /api/v1/geography/states/{stateId}/districts
GET /api/v1/geography/districts/{districtId}/subdistricts
GET /api/v1/geography/subdistricts/{subdistrictId}/villages
GET /api/v1/villages/search?q=&stateId=&districtId=&cursor=&limit=
GET /api/v1/villages/{villageId}
```

Search requires a minimum normalized query length, bounded limit, and abuse controls. Results include hierarchy and alternate/local name but no user counts by default.

## Village home and feed

```http
GET /api/v1/villages/{villageId}/home
GET /api/v1/villages/{villageId}/feed?types=&categories=&cursor=&limit=
```

`home` is a compact composition response: selected urgent notices, upcoming events, directory freshness prompt, and a short feed preview. It should not return complete collections. `feed` returns a discriminated union of post, announcement, and event summary cards with stable `kind` and per-kind payload.

Trade-off: a composed feed couples UI and API versions but prevents many weak-network requests. Keep the response small and additive.

## Posts, comments, reactions, and saves

```http
GET    /api/v1/villages/{villageId}/posts?category=&cursor=&limit=
POST   /api/v1/villages/{villageId}/posts
GET    /api/v1/posts/{postId}
PATCH  /api/v1/posts/{postId}
DELETE /api/v1/posts/{postId}
GET    /api/v1/posts/{postId}/comments?cursor=&limit=
POST   /api/v1/posts/{postId}/comments
PATCH  /api/v1/comments/{commentId}
DELETE /api/v1/comments/{commentId}
PUT    /api/v1/posts/{postId}/reactions/{reactionType}
DELETE /api/v1/posts/{postId}/reactions/{reactionType}
PUT    /api/v1/me/saved-posts/{postId}
DELETE /api/v1/me/saved-posts/{postId}
```

Post create accepts text, category, language, and ready media asset IDs. The API resolves `authorUserId` from authentication. It never accepts publisher badges, verification state, or arbitrary object keys.

## Announcements

```http
GET  /api/v1/villages/{villageId}/announcements?status=&priority=&cursor=&limit=
POST /api/v1/villages/{villageId}/announcements
GET  /api/v1/announcements/{announcementId}
PATCH /api/v1/announcements/{announcementId}/draft
POST /api/v1/announcements/{announcementId}/publish
POST /api/v1/announcements/{announcementId}/corrections
POST /api/v1/announcements/{announcementId}/pin
DELETE /api/v1/announcements/{announcementId}/pin
POST /api/v1/announcements/{announcementId}/expire
GET  /api/v1/announcements/{announcementId}/revisions
```

Publishing and correction endpoints require an `Idempotency-Key`, expected version, reason where applicable, and scoped permission. Critical priority uses a distinct permission.

## Events and reminders

```http
GET    /api/v1/villages/{villageId}/events?from=&to=&cursor=&limit=
POST   /api/v1/villages/{villageId}/events
GET    /api/v1/events/{eventId}
PATCH  /api/v1/events/{eventId}
POST   /api/v1/events/{eventId}/cancel
PUT    /api/v1/events/{eventId}/rsvp
DELETE /api/v1/events/{eventId}/rsvp
PUT    /api/v1/events/{eventId}/reminder
DELETE /api/v1/events/{eventId}/reminder
```

The RSVP response includes aggregate counts but not an attendee list unless a later, privacy-reviewed requirement adds it.

## Local directory and corrections

```http
GET  /api/v1/villages/{villageId}/directory?category=&q=&cursor=&limit=
GET  /api/v1/directory/{entryId}
POST /api/v1/directory/{entryId}/correction-suggestions
```

Curator/admin operations:

```http
POST  /api/v1/admin/villages/{villageId}/directory
PATCH /api/v1/admin/directory/{entryId}/draft
POST  /api/v1/admin/directory/{entryId}/publish
GET   /api/v1/admin/villages/{villageId}/correction-suggestions
POST  /api/v1/admin/correction-suggestions/{suggestionId}/approve
POST  /api/v1/admin/correction-suggestions/{suggestionId}/reject
```

Public contact fields must be deliberately marked publishable. Internal verification notes/evidence never appear in public DTOs.

## Media

```http
POST /api/v1/media/upload-grants
POST /api/v1/media/assets/{assetId}/finalize
GET  /api/v1/media/assets/{assetId}
DELETE /api/v1/media/assets/{assetId}
```

Grant request:

```json
{
  "purpose": "postImage",
  "declaredContentType": "image/jpeg",
  "declaredBytes": 482193,
  "sha256": "base64url-or-hex"
}
```

Grant response contains asset ID, method, short-lived URL, required headers, byte limit, and expiry. Finalize references only the server-issued asset ID. A `Processing` response is normal; clients poll with backoff or wait for the resource query to update.

## Reports and moderation

Resident endpoints:

```http
POST /api/v1/reports
GET  /api/v1/me/reports/{reportId}
POST /api/v1/moderation-actions/{actionId}/appeals
```

Moderator endpoints:

```http
GET  /api/v1/admin/moderation/cases?villageId=&status=&cursor=&limit=
GET  /api/v1/admin/moderation/cases/{caseId}
POST /api/v1/admin/moderation/cases/{caseId}/assign
POST /api/v1/admin/moderation/cases/{caseId}/actions
POST /api/v1/admin/moderation/actions/{actionId}/reverse
GET  /api/v1/admin/moderation/appeals?scope=&status=&cursor=&limit=
POST /api/v1/admin/moderation/appeals/{appealId}/decide
```

The server derives target village from the target resource, not from a trusted report body. It verifies moderator scope on every read and action.

## Notifications

```http
GET    /api/v1/me/notifications?cursor=&limit=
POST   /api/v1/me/notifications/{notificationId}/read
POST   /api/v1/me/notifications/read-all
GET    /api/v1/me/notification-preferences
PUT    /api/v1/me/notification-preferences
POST   /api/v1/me/devices
DELETE /api/v1/me/devices/{deviceId}
```

Device registration accepts an Expo token and app metadata. Store tokens encrypted or as a protected provider reference, redact them from responses/logs, and mark invalid tokens from push receipts.

## Administration

```http
GET   /api/v1/admin/villages
POST  /api/v1/admin/villages
PATCH /api/v1/admin/villages/{villageId}/activation
GET   /api/v1/admin/role-assignments
POST  /api/v1/admin/role-assignments
DELETE /api/v1/admin/role-assignments/{assignmentId}
GET   /api/v1/admin/organizations
POST  /api/v1/admin/organizations
POST  /api/v1/admin/organizations/{organizationId}/verifications
POST  /api/v1/admin/verifications/{verificationId}/revoke
POST  /api/v1/admin/users/{userId}/suspensions
POST  /api/v1/admin/suspensions/{suspensionId}/revoke
GET   /api/v1/admin/audit-events?cursor=&limit=&actorId=&villageId=&action=
```

All writes require an explicit reason and expected version where concurrent edits are possible. High-impact operations can require recent staff authentication.

## Cursor pagination

Request:

```http
GET ...?limit=20&cursor=opaque
```

Response:

```json
{
  "items": [],
  "page": {
    "nextCursor": "opaque-or-null",
    "hasMore": false
  }
}
```

Cursors are opaque, signed or integrity-protected, and encode a stable sort key. Default limit 20, maximum 50 unless an admin export has a separate asynchronous design. Do not return total counts for every feed page.

## Error format

Use `application/problem+json`:

```json
{
  "type": "https://docs.example.invalid/problems/validation",
  "title": "The request could not be accepted",
  "status": 422,
  "code": "validation_failed",
  "traceId": "01…",
  "errors": {
    "body": ["post_body_required"]
  }
}
```

- `400`: malformed transport/JSON/query.
- `401`: missing/invalid authentication.
- `403`: authenticated but not permitted; avoid leaking inaccessible resource detail.
- `404`: absent or intentionally concealed.
- `409`: state/concurrency/idempotency conflict.
- `413`: payload too large.
- `422`: semantically invalid request.
- `429`: rate limited, with safe `Retry-After`.
- `503`: temporary dependency failure when the operation cannot safely continue.

Messages shown to users come from client localization by stable `code`; server `title` is safe fallback text and contains no sensitive data.

## Idempotency and concurrency

- Require `Idempotency-Key` for post/event/announcement creation, publish/correct, upload finalize, and moderation actions that clients may retry.
- Scope keys to authenticated user, route, and canonical request hash. Retain results for a bounded period.
- Return the original safe response on exact retries; return `409 idempotency_key_reused` for a different request.
- Use `ETag` or explicit `version` for operator edits and return `409/412` with current safe metadata on conflict.
- Reaction, save, preference, RSVP, and block operations use idempotent `PUT`/`DELETE`.

## Authorization contract examples

| Operation | Required checks |
|---|---|
| Read public village feed | Village active; visibility policy; blocked/removed filtering |
| Create post | Authenticated, account active, village active, membership/policy permits, not suspended, limits pass |
| Edit post | Owner or authorized moderator; status permits; target village independently loaded |
| Publish announcement | Active scoped assignment, priority permission, organization verification if claiming verified source |
| Moderate report | Moderator assignment covers target resource's village; action allowed by role |
| Switch selected village | Active user-village relation; this affects preference only |
| Delete account | Recent authentication, no conflicting security hold; revoke all sessions immediately |

## Caching and offline semantics

- Public/reference GETs may return `ETag`, `Cache-Control`, and `Last-Modified` where correct.
- Personalized feeds and moderation responses are private/no-store or tightly controlled.
- The client may display cached content with an explicit freshness timestamp.
- A network timeout on a write is `unknown`, not `failed`; idempotency lets the client safely resolve status.
- Offline drafts are client objects until accepted by a create endpoint. Their local IDs do not become server IDs.

## OpenAPI delivery gate

Before each feature implementation is complete:

1. Endpoint DTOs, examples, auth requirements, status codes, and error codes appear in generated OpenAPI.
2. The spec passes lint and breaking-change comparison against the main branch.
3. The TypeScript API client regenerates without handwritten patches.
4. Contract tests prove representative success, unauthorized, forbidden, validation, concurrency, and rate-limit responses.
5. Sensitive schema fields do not appear in public/admin contracts outside their intended scope.