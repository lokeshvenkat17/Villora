# Task 2 plan: sign-in with a local fake provider

Status: **Approved 2026-12-15; local slice built.** Done: 2.0–2.5, 2.6 (enroll and disable), 2.7 for the browser, 2.8 docs. Not yet: the Android SecureStore path in the app (the API's native transport is built and tested), `identity revoke-sessions` (disable already revokes), and Firebase. See [local sign-in guide](../../../docs/operations/local-sign-in.md).

## Scope

Build sign-in end to end on the developer machine using a **local fake sign-in provider**: it accepts a made-up phone number and a made-up code that only exist in local configuration. No SMS is sent, no account is created at Firebase or any other provider, and nothing is deployed.

Firebase (configured test phone numbers on the free Spark plan) is a later, separate step. It reuses everything below and only adds a second adapter.

Out of scope here: joining villages (task 4), staff/admin sign-in and roles (task 5), real SMS, public registration.

## Decision needed first: how a signed-in session is checked

[ADR 0003](../../../docs/phase-0/adr/0003-managed-otp-boundary.md) (Accepted) says Villora's short-lived access credential is a **signed token**. The [session proposal](adr-session-model.md) asks to amend that one sentence to an **opaque session key** that the API looks up in PostgreSQL on every request. Everything else in ADR 0003 stays: the managed provider boundary, the `(issuer, subject)` → internal user mapping, rotating hashed refresh keys with reuse detection, explicit revocation and a separate staff policy.

**Recommendation for this project: opaque session keys.**

- Villora is one API with one database. Every signed-in request already reads PostgreSQL to check membership and roles, so a signed token saves nothing here.
- Logout, "sign out everywhere", a lost phone and account deletion take effect on the next request, instead of after the token's remaining lifetime.
- There is no private signing key to create, protect, rotate and roll over. That matters for a sole maintainer.
- The cost is one indexed lookup per signed-in request (about a millisecond), and signed-in requests fail if the database is down. They would fail anyway, because the data lives there.
- Revisit only if Villora is ever split into separately deployed services that cannot reach the session table.

If approved, record it as **ADR 0008 "Opaque server-side sessions"**, which amends the session sentence of ADR 0003. ADR 0003's text is not rewritten; it gets a one-line "Session credential amended by ADR 0008" note.

The proposal's starting limits are fine for a single user and stay configurable: access key 10 minutes, session 7 days idle and 30 days at most, silent renewal in the background.

## Steps (one or more commits each, pushed when green)

| Step | What gets built | How it is checked |
|---|---|---|
| 2.0 Decision record | ADR 0008 and the ADR 0003 note, if approved. | Owner approval recorded. |
| 2.1 Identity tables (migration) | Schema `identity`: users (status: active/disabled/deleted), external identities (unique issuer + subject), enrollments (the allowlist of who may sign in), sessions (one per sign-in), session keys and spent refresh keys stored only as keyed hashes. Schema `audit`: append-only security events. Additive migration only. | Migration on empty PostgreSQL 19; constraints tested; no pending model changes. |
| 2.2 Provider boundary and local fake | An adapter interface that turns a proof into `(issuer, subject, signed-in time)`. The local fake reads synthetic numbers and codes from user-secrets, never from committed files. The API refuses to start if the fake is configured outside Development/Test or on a non-loopback address. | Startup guard tests; fake absent → routes return 404. |
| 2.3 Challenge and verify (local only) | `POST /auth/otp/challenges` and `/verify` from the API contract. Same answer for known and unknown numbers. Limits: 1 start per minute and 3 per hour per number, 5 tries per code, then 15-minute cooldown. No codes stored. | HTTP tests for generic answers, throttling and expiry with an injected clock. |
| 2.4 Exchange and session start | `POST /auth/external/exchange` checks the proof once, requires an enrollment, creates the user on first sign-in (exactly one, even under concurrent attempts) and starts a session. Android/native gets keys in the response body; the browser gets `HttpOnly` cookies plus a CSRF token (`GET /auth/csrf`). `GET /me` returns the signed-in user. | Concurrency test for one user; unenrolled or disabled → generic 401; cookie flags and CSRF rejection tests. |
| 2.5 Renewal and sign-out | `POST /auth/sessions/refresh` rotates both keys atomically; reusing an old refresh key ends the whole session. `DELETE /auth/sessions/current` and `DELETE /auth/sessions`. Every signed-in request checks expiry, revocation and account status. | Replay, concurrent refresh, immediate logout and disablement tests. |
| 2.6 Operator commands | Because there is no admin screen yet: `identity enroll`, `identity disable` and `identity revoke-sessions`, run like `migrate`, each writing a security event. | CLI tests; audit rows contain actor, target, reason, time and correlation ID. |
| 2.7 App screens | Expo: phone entry, code entry, "Preview sign-in does not verify a real phone number", signed-in state, sign-out, session expiry. Android keeps the refresh key in Expo SecureStore (new dependency `expo-secure-store`, part of Expo). The browser uses cookies only, never local storage. For local browser testing the API serves the exported web app from the same address, because cookies must not cross origins. | Jest tests; manual browser walk-through in English and Telugu; no secrets in bundles (existing client-isolation tests). |
| 2.8 Evidence and docs | Operations guide for enrolling yourself locally, redaction tests (no phone numbers, codes or keys in logs), task status. | Full CI green, including PostgreSQL tests. |

## What the owner does

- Approve or change the session decision above.
- Approve the `identity` and `audit` tables (step 2.1).
- Locally, enroll yourself once with a synthetic number of your choice (`identity enroll`), stored only in your user-secrets.

## Single-maintainer notes

- Enrollment still applies even with one user: the API never creates accounts for unknown numbers.
- Later features need two people by design. For example, the person who submits an event cannot approve it (task 7). Locally that is handled with a second synthetic account, not by relaxing the rule.
