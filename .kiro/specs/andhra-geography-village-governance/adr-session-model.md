# Proposed decision: Villora sessions after identity exchange

Status: **Accepted 2026-12-15 as [ADR 0008](../../../docs/phase-0/adr/0008-opaque-server-side-sessions.md)** for the session credential, limits and transports. The staff and bootstrap sections are accepted in principle and are implemented in task 5. Original status: Proposed, not accepted. Decision owner: product owner. This spec-local proposal has no ADR number and reserves none.

[ADR 0003](../../../docs/phase-0/adr/0003-managed-otp-boundary.md) owns provider validation and identity mapping. This proposal complements it but requests one explicit amendment: use opaque, server-checked access handles **instead of** its short-lived asymmetric access tokens. Its refresh, revocation and staff requirements still apply. [ADR 0007](../../../docs/phase-0/adr/0007-zero-cost-preview-deployment.md) remains unchanged. Until the owner explicitly accepts the amendment and this session model, ADR 0003 controls; do not implement either path on the strength of this proposal.

## Identity exchange and environment boundary

The API selects one identity adapter at startup, not from a request. The adapter validates proof and returns an immutable `(issuer, subject)`, authentication time and assurance level. Identity resolves that pair to a Villora `UserId`. Domain modules receive a Villora actor, never a provider token or a phone number as identity. An external proof is accepted only at `/api/v1/auth/external/exchange`, never as a bearer credential for resource endpoints. Require fresh sign-in (proposed: within five minutes), validate signature, expected issuer, audience, expiry and revocation, and consume each proof only once until expiry using a keyed digest. Reject stale proofs even if the provider SDK silently renewed a token.

- Local development and CI: use a deterministic fake adapter over synthetic personas for repeatable outcomes. Only synthetic evidence is deterministic; session secrets still use cryptographic randomness. Permit the fake only in isolated local/test hosts with local/test data. No deployed fake, client-selected identity header or fallback when provider validation fails.
- Closed preview: accept only the designated Firebase project's configured fictional phone identities mapped to named, allowlisted adult testers. First valid exchange may create the internal account and unique identity mapping transactionally only for a pre-enrolled, unclaimed issuer/subject invitation. Concurrent first logins converge on one user. No public or phone-only account creation. The sign-in screen must say: “Preview sign-in does not verify a real phone number.” No real SMS, billing method or overages. Keep configured numbers and codes in provider configuration and distribute privately; never ship them in a bundle, fixture, screenshot or document.
- Production: no adapter enabled by this decision. Defer real SMS provider selection, carrier/DLT review, abuse controls and budget to a funded decision. Neither fake nor Firebase preview identities migrate into production sessions.

Use separate stores, secret keys, issuers/audiences and browser origins for local, CI, preview and any future production deployment. Bind each session to its environment, client channel and resident/staff audience. Reject mismatches before actor creation; refuse startup on a deployed fake, shared session store or missing isolation settings. A build label or token prefix is not an isolation control.

## Session lifecycle

After exchange, mint independent 256-bit random opaque access and refresh values. Store only indexed, purpose-separated keyed hashes in PostgreSQL. One sign-in creates one client session (a refresh family); record its user, binding, deadlines, assurance and revocation state. A protected request must resolve the access hash, check deadlines, family and current account state, then authorize against current ownership, resource village, applicable relationships, scoped roles, organization verification and lifecycle. A selected village conveys no authority or proof of residence. Fail closed if authoritative state is unavailable.

Rotate at `/api/v1/auth/sessions/refresh`: lock the family, verify the presented hash and binding, mark the refresh value spent, invalidate the old access handle, and persist the new pair atomically before responding. Retain spent digests through family expiry. Presentation of a spent refresh value revokes the entire family, including its latest access handle, and records a redacted security event. Clients serialize refreshes, including across browser tabs; if a response is lost, require fresh sign-in rather than accepting a spent value again.

Logout revokes the current family before clearing client state. Logout-all, suspension, account deletion or confirmed account compromise revoke all families immediately. Removing a tester's allowlist entry also stops new exchanges and revokes their sessions. Apply expiry and revocation on every use; cleanup may wait until the free service is awake. Never depend on scheduled work to deny access.

## Transport by client

| Client | Proposed credential handling |
| --- | --- |
| Native Expo app | Keep access in memory and refresh only in OS-backed Expo SecureStore. Use TLS and an Authorization bearer header for access; send refresh only to the refresh endpoint. Clear on logout or terminal refresh failure. Never persist either in AsyncStorage, drafts or the query cache. |
| Static-exported Next.js admin | Serve assets and `/api/v1` from the same HTTPS origin. The API, not Next.js, sets host-only `Secure; HttpOnly; SameSite=Strict` cookies, with access scoped to the API and refresh scoped to its endpoint. Use distinct staff cookies and audience. No runtime Next.js session server or secrets in the export. |
| React Native web | Use the same browser-cookie flow and CSRF checks as admin, with resident scope. No SecureStore shim, localStorage or token-bearing JSON response. If same-origin API hosting is unavailable, leave authenticated web features disabled. |

Use separate browser and native transport contracts; do not select a token-returning response via an untrusted client flag on a cookie-authenticated request. For every unsafe browser request, including exchange, refresh and logout, require the exact expected Origin and a custom header carrying an unpredictable synchronizer token bound to the session (short-lived anonymous context before exchange). Deliver the CSRF token through a same-origin, no-store response and keep it in memory; rotate on login. Reject missing or mismatched checks. No credentialed cross-origin API access, GET mutations, or credentials in URLs. Clear cookies with their original scope; session responses are `Cache-Control: no-store`.

## Proposed limits, not production defaults

| Control | Starting limit and enforcement |
| --- | --- |
| Resident session | Access: 10 minutes. Refresh family: 7 days idle since last successful rotation, 30 days absolute from sign-in. Rotation never extends the absolute deadline. |
| Staff session | Access: 5 minutes; 15 minutes idle, 8 hours absolute. Require a new successful staff MFA assertion within the last 5 minutes for high-impact actions. Refresh does not advance assurance time. |
| Sign-in starts and verification | Where the challenge is controlled, allow 1 start/minute and 3/hour per keyed phone identifier, 20/hour per network bucket; 5 attempts/challenge, 5-minute challenge expiry and 15-minute cooldown on exhaustion. Never generate or store OTPs. Firebase owns its configured test flow: API exchange limits do not throttle calls made directly to Firebase. Keep real SMS disabled at the provider. |
| Exchange and refresh | Exchange: 5 failed attempts/15 minutes per known subject or anonymous client bucket and 30 attempts/15 minutes per network bucket. Refresh: 6 attempts/minute per family and 60/minute per network bucket. Return generic errors and `429` with `Retry-After` for throttling, without disclosing account or allowlist existence. |

Enforce applicable limits server-side with bounded, expiring counters; derive network buckets from trusted ingress and privacy-preserving keyed identifiers. Do not trust caller-supplied forwarding or device identifiers as the sole limiter. Alert before free quotas and suspend sign-in before provider ceilings, never switch to paid delivery. Record security events with actor when known, scope, target, reason, timestamp and correlation ID in restricted append-only audit. Redact before logging: no OTPs, phone numbers, token values, credential headers, cookies, CSRF secrets, raw proofs, request bodies or full IP addresses.

## Privileged staff and bootstrap authority

Resident or preview phone sign-in cannot establish or upgrade to a staff session. Require a separate named staff identity under a maintained MFA policy (e.g., password plus passkey or TOTP), validated for the staff audience. Enforce current scoped grants on each admin operation and recent MFA for role grants, recovery, moderation overrides and other high-impact actions. Refresh, UI visibility and client claims cannot substitute for MFA.

Only the product owner can authorize initial staff enrollment, naming the person, environment, scope and expiry out of band. A designated operator verifies identity and MFA enrollment, records the approval and grant in append-only audit, then closes the one-time bootstrap process. No first-user-wins endpoint, default administrator or standing bootstrap credential. Recovery requires renewed owner authorization, audited re-enrollment and revocation of previous sessions. If stronger authentication or bootstrap authority is unavailable, privileged endpoints stay disabled, even if static admin assets are served.

## Alternatives and acceptance gate

| Alternative | Why not choose it here? |
| --- | --- |
| Present the provider token directly on every request | Avoids a Villora token store but couples resource authentication to provider credentials. Immediate per-client logout and separate staff assurance still need application state. Use exchange only, not a parallel provider-token bootstrap path. |
| Signed Villora access JWT plus rotating refresh | Matches ADR 0003 and permits offline signature checks. Immediate revocation and mutable grants still need current server state; signing-key rollover and claim freshness add work without removing that lookup. Opaque handles trade offline validation for one indexed lookup in the existing monolith. |
| Feature gates alone | Useful to keep exchange, authenticated web or staff operations off until ready. A UI flag, enabled route or preview build is not an authenticated actor. Server-side gates may deny a capability, never bypass identity or authorize it. |

Before implementation, the product owner must explicitly record acceptance of the opaque-token amendment, limits, client transports, isolation rules and staff bootstrap authority, and reconcile ADR 0003 in the decision record. No implied acceptance from an enabled feature flag or an approved geography feature. Before enabling any session capability, require evidence for cross-environment rejection, replay and concurrent refresh, immediate revocation, expiry under sleeping compute, cookie/CSRF enforcement on both web clients, native secret storage, MFA freshness, throttling and log redaction. This proposal provisions no infrastructure or credentials and does not authorize production SMS.
