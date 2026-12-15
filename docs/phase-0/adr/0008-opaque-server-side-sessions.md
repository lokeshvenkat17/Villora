# ADR 0008: Use opaque server-side session keys

- **Status:** Accepted
- **Date:** 2026-12-15
- **Approved by:** Product owner
- **Amends:** [ADR 0003](0003-managed-otp-boundary.md), its session sentence only ("short-lived asymmetric access tokens")
- **Proposal:** [session model](../../../.kiro/specs/andhra-geography-village-governance/adr-session-model.md)

## Context

ADR 0003 said that if Villora issues sessions, the short-lived access credential is an asymmetrically signed token. Villora is one API with one PostgreSQL database. Every signed-in request already reads current account, membership and role state from that database, so offline signature checks save no work. Signed tokens cannot be withdrawn before they expire, and they add a private signing key to create, protect and rotate.

## Decision

After a provider proof is exchanged, Villora issues two random 256-bit values: a short-lived **access key** and a rotating **refresh key**. The database stores only keyed HMAC-SHA256 hashes of them, in `identity.sessions`. Every signed-in request looks up the access hash and checks expiry, revocation and account status.

- **Lifetimes (configurable):** access 10 minutes; session 7 days idle and 30 days absolute. Renewal never extends the absolute deadline.
- **Refresh:** rotates both keys atomically. A refresh key that has already been used revokes the whole session (`identity.spent_refresh_keys`).
- **Revocation:** sign-out, sign-out everywhere, account disablement and allowlist removal take effect on the next request.
- **Transports:** native apps receive keys in JSON and send `Authorization: Bearer`. Browsers receive `HttpOnly; Secure; SameSite=Strict` host-only cookies, and every unsafe request needs the same-origin `Origin` plus a CSRF token. The two use separate routes.
- **Unchanged from ADR 0003:** the managed provider boundary, `(issuer, subject)` → internal user mapping, no phone number as identity, and a stronger separate staff policy.

## Consequences

- Immediate revocation and no signing-key management.
- One indexed lookup per signed-in request. If the database is unavailable, signed-in requests fail; they would fail anyway because the data is there.
- The hashing key (`Identity:TokenHashKey`) is a secret. It must be configured outside Development; rotating it ends every session.
- Revisit only if Villora is split into separately deployed services that cannot reach the session table.

## Alternatives

- **Signed access tokens (ADR 0003 as written):** offline checks, but residual access until expiry, or a database check anyway for immediate revocation.
- **Provider tokens on every request:** couples every endpoint to the provider and gives no Villora-controlled logout.
