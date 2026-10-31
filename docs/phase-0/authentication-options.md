# Mobile OTP authentication options

**Status:** Production decision deferred; zero-cost preview decision accepted  
**Pricing checked:** 31 October 2026; taxes, DLT/registration, retries, carrier fees, support plans, and currency conversion are excluded.

## Zero-cost preview decision

Use Firebase configured fictional/test phone numbers only. No SMS is sent, no Blaze/pay-as-you-go plan is enabled, and accounts are allowlisted for named testers. The UI must label this as preview authentication and must not imply real phone ownership was verified.

This validates the OTP interaction and provider-token boundary but not Indian carrier delivery, DLT, pumping resistance, or public registration. Real mobile OTP remains a production gate. Firebase documents that verification-code SMS is available only on Blaze, while [configured test phone numbers](https://cloud.google.com/identity-platform/docs/test-phone-numbers) do not send SMS.

Content from the linked source is rephrased for compliance with licensing restrictions.

## Requirements

- Indian mobile-number OTP for Android and iOS Expo development builds.
- Managed code generation/verification or a managed identity service. Villora must not store OTP values.
- Server-verifiable proof with replay protection.
- Rate limits by phone/IP/device, anti-enumeration responses, spend caps, and abuse analytics.
- Test numbers or a no-SIM test path for CI and review builds.
- Account disable/delete, subject mapping, audit events, and provider outage handling.
- DLT/template/sender compliance and delivery evidence for Indian carriers.
- No dependency on a user's selected village for authentication or authorization.

## Integration models

### A. Provider-issued identity tokens

The mobile app verifies the number with an identity provider. It sends the provider token to Villora. The API validates signature, issuer, audience, expiry, and phone-verification claim, then maps `(issuer, subject)` to an internal user.

**Benefits:** The provider handles sessions, refresh, OTP lifecycle, and much abuse protection.  
**Costs:** Native Expo integration and provider migration are harder; business account suspension still needs an API check; identity-provider pricing can combine MAU and SMS charges.

Suitable candidates: Firebase Authentication/Identity Platform or Amazon Cognito.

### B. Server-orchestrated managed verification

The app asks the Villora API to start and verify a challenge. The API calls a managed OTP verification service. After success, Villora issues short-lived access and rotating refresh tokens and owns session revocation.

**Benefits:** Best fit for India-specific providers and provider switching; clients see one Villora protocol.  
**Costs:** Villora owns session security, refresh rotation, token theft response, and staff authentication. This is more security-sensitive application code.

Suitable candidates: MSG91 OTP/OTP Widget or Twilio Verify. Use ASP.NET Core authentication primitives and audited token/session handling; do not invent cryptography.

## Options

| Option | Strengths | Risks/limitations | Cost shape | Fit |
|---|---|---|---|---|
| Firebase Auth / Identity Platform | Mature mobile identity, provider tokens, emulator/test support, device attestation ecosystem | Native React Native/Expo development build integration; provider lock-in; the current [Firebase Phone Number Verification carrier/pricing page](https://firebase.google.com/docs/phone-number-verification/pricing) does not list India. That page alone does not prove Firebase Auth SMS is unavailable, so exact product coverage and billing need direct confirmation | Phone verification is usage-based and requires billing for production; get a written India quote | Good only after India carrier proof |
| Amazon Cognito | Standards-based managed identity, JWT validation, strong AWS integration | Cognito configuration complexity; SMS uses SNS and separate pricing; Indian sender/registration setup remains; Essentials defaults may cost beyond free MAUs | Essentials shows a 10,000 direct-sign-in MAU free tier and then MAU charges; SMS separate on the [official pricing page](https://aws.amazon.com/cognito/pricing) | Good if hosting on AWS and team has AWS identity experience |
| MSG91 managed OTP + Villora sessions | India-focused routing, DLT familiarity, local commercial fit, provider manages OTP verification | Villora owns tokens/sessions; evaluate SLA, data handling, SDK/API quality, lockout/fraud controls, support, and test environment | Quote/usage based; the [MSG91 OTP Widget pricing page](https://msg91.com/in/pricing/otpwidget) states there is no monthly subscription fee, but exact India rates must be obtained in writing | **Leading pilot candidate** if proof succeeds |
| Twilio Verify + Villora sessions | Turnkey verification, global channels, built-in rate/fraud controls, clear APIs | Expensive at Indian scale and India SMS route price can be high; Villora owns sessions; DLT/registration still relevant | [Twilio Verify](https://www.twilio.com/en-us/verify/pricing) lists $0.05 per successful verification plus channel/destination fees | Strong benchmark/fallback, likely not cheapest |
| Supabase Auth + SMS provider | Managed JWT/auth layer and phone login | Adds another platform while still requiring/configuring an SMS provider; overlaps with ASP.NET/PostgreSQL architecture | Supabase plan plus third-party SMS; [Supabase docs](https://supabase.com/docs/guides/auth/phone-login) describe SMS/WhatsApp provider use | Not recommended without broader Supabase adoption |
| Fully custom OTP | Full control | Highest fraud, delivery, compliance, and security burden; false economy | Engineering + SMS + operations | Reject |

Content from linked sources is rephrased for compliance with licensing restrictions.

## Recommendation

Run a one-week technical and commercial proof comparing **MSG91** and **Firebase Authentication**, with **Twilio Verify** as the control. Do not accept a provider based on a demo to one carrier.

If MSG91 satisfies the criteria, use server-orchestrated verification and Villora sessions because India delivery, DLT support, and predictable local support are likely to matter most. Keep the session implementation deliberately small and security-reviewed. If the team does not have the capacity to own secure refresh-session behavior, choose a provider-issued token model even at higher cost.

The selected provider is an ADR approval, not an implementation detail.

## Proof matrix

Test prepaid and postpaid numbers, ported numbers where available, and the major carriers represented in the pilot region. Use consenting team/test participants only.

| Criterion | Required evidence |
|---|---|
| Delivery | Success rate and p50/p95 time by carrier, language/template, and time of day |
| Compliance | Written responsibility split for PE/DLT, sender/header, template registration, consent/service classification, and data location |
| Abuse | Per-number/IP/device limits, retry controls, pumping protection, spend caps, alerting, and blocked-country controls |
| Expo | Android/iOS development-build flow, deep links/reCAPTCHA or native challenge behavior, release signing, and test numbers |
| Backend | Server verification, signed-token validation or challenge API, idempotency, timeout behavior, and webhook authentication if used |
| Operations | Dashboard, delivery receipts, redacted logs, support response, incident status, and export/delete APIs |
| Privacy | Subprocessors, retention, cross-border transfer, deletion, DPA, and breach notice terms |
| Cost | 1k, 10k, and 100k successful monthly logins with 1.2 and 1.8 attempts per success; setup and GST separate |
| Accessibility | Autofill where available, paste support, screen-reader labels, resend countdown announced without trapping users |

TRAI states that senders of OTP, transactional, service, or commercial bulk messages must meet requirements including Principal Entity registration, headers, and content templates. Confirm the exact current obligations with the selected provider and counsel using [TRAI's sender guidance](https://www.trai.gov.in/advice-to-senders).

## Provider-neutral boundary

Keep provider concepts at the edge:

```text
StartChallenge(phone, locale, deviceRiskContext) -> challengeId, resendAfter, expiresAt
VerifyChallenge(challengeId, code, deviceRiskContext) -> verifiedSubject, verifiedAt
```

If provider-issued identity tokens are chosen, replace this with an `ExternalTokenValidator` at the API boundary. Domain code receives only `UserId` and an authenticated actor context. It must not know Firebase, Cognito, MSG91, or Twilio types.

Do not build a runtime multi-provider routing engine in MVP. One production provider and one fake/test implementation are enough. A fallback provider can be added after an actual reliability need and compliance review.

## Villora session profile if server-orchestrated

- Access token: signed asymmetric JWT, 5–15 minute lifetime, strict issuer/audience, minimal claims (`sub`, session ID, auth time). Do not place mutable roles or selected village in claims as authority.
- Refresh token: opaque 256-bit random value, stored only in OS secure storage; server stores a slow/keyed hash, token family, expiry, and rotation lineage.
- Rotate on every refresh. Reuse revokes the family.
- Re-check user disabled/suspended state on refresh and on sensitive requests.
- Revoke all sessions on account deletion, phone change, suspected takeover, or administrator security action.
- Mobile app logs out locally if refresh becomes invalid. Offline cached public data can remain only according to user-facing privacy settings.
- Staff/admin authentication should use a separate policy with phishing-resistant MFA, not resident SMS OTP alone.

## OTP endpoint behavior

- `POST /api/v1/auth/otp/challenges` always returns a generic accepted shape for valid syntax.
- Normalize to E.164 on the server and initially allow only approved countries (India for pilot).
- Never log the code or full number. Do not reveal whether a phone already has an account.
- Enforce resend cooldown, maximum active challenge, attempt count, IP/device/phone windows, and daily spend limits.
- `POST /api/v1/auth/otp/challenges/{id}/verify` is idempotent for the same successful challenge but cannot be replayed to mint unlimited sessions.
- Return stable error codes such as `otp_invalid_or_expired` without distinguishing sensitive state.

## Cost warning

OTP is a variable and abuse-sensitive cost. At 10,000 successful monthly verifications, Twilio's base verification fee alone would be $500 before India delivery fees. Retries can add delivery costs even when users never complete verification. Budget alerts, provider caps, cooldowns, test-number separation, and dashboards are launch requirements.