# ADR 0003: Use managed OTP behind a provider-neutral identity boundary

- **Status:** Accepted; funded-production provider selection deferred
- **Date:** 2026-10-31
- **Approved by:** Product owner
- **Depends on:** Future real-SMS budget and India carrier/compliance proof
- **Amended by:** [ADR 0008](0008-opaque-server-side-sessions.md), which replaces the signed access token with an opaque server-side key. The rest of this ADR is unchanged.

## Preview profile

ADR 0007 uses Firebase configured fictional/test phone numbers for allowlisted testers. It sends no SMS and does not prove real phone ownership. The provider-neutral identity mapping in this ADR still applies. Production provider selection remains unresolved.

## Context

Residents need mobile OTP. OTP delivery in India has carrier, DLT/template, fraud, cost, and support constraints. Authentication proves phone control but not residence or organization authority. Villora authorization and account status must remain independent of the provider.

## Decision

Use one managed OTP/identity provider in production plus one deterministic fake for tests. Map immutable `(issuer, subject)` or verified provider subject to an internal `UserId`. Domain and authorization code receive only Villora actor context.

Do not build custom OTP generation or a runtime multi-provider router. Select between provider-issued identity tokens and server-orchestrated verification only after the proof in `authentication-options.md`.

If Villora issues sessions, use short-lived asymmetric access tokens, rotating opaque refresh tokens stored hashed server-side, family reuse detection, and explicit revocation. Staff use a stronger separate policy.

## Consequences

### Positive

- Delivery/code lifecycle is outsourced while business authorization remains portable.
- Provider identifiers do not leak across domain modules.
- A future migration is possible through identity linking rather than replacing user IDs.

### Negative

- A small adapter/mapping boundary must be maintained.
- Provider migration still needs user relinking and careful session transition.
- Server-orchestrated choice adds substantial session-security responsibility.
- OTP remains a variable, abuse-sensitive cost.

## Candidates

MSG91 plus Villora sessions is the leading India-focused pilot candidate. Firebase is the leading provider-issued-token candidate pending written India coverage/cost. Twilio Verify is a benchmark/fallback. Cognito is strongest if AWS becomes the platform standard.

## Rejected alternatives

- **Custom OTP generation/delivery:** unnecessary security and fraud burden.
- **Phone number as primary key:** mutable, sensitive, and provider/country coupled.
- **Roles embedded as long-lived token authority:** roles/suspensions change and must be checked server-side.

## Acceptance evidence

Carrier delivery/time, Expo release-build integration, sandbox/test mode, DLT responsibility, rate/fraud controls, data retention/location, delete/export, incident support, and total cost at 1k/10k/100k monthly successful logins.