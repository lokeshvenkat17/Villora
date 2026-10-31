# Villora security and privacy guardrails

- Treat all client values, tokens before validation, provider callbacks, uploads, imported data, user text, object metadata, and fetched content as untrusted.
- Derive the actor from validated authentication. Authorize every protected operation on the server using current account/suspension state, resource ownership, resource village, active relationship where required, scoped role, organization verification, and resource lifecycle.
- A selected village, hidden UI, client-supplied owner ID, or mutable role claim never grants access.
- Apply least privilege. Village roles cannot cross villages; organization roles cannot cross organization/verification scope; moderator does not imply publisher.
- Privileged staff require a stronger approved authentication policy than resident SMS OTP and recent authentication for high-impact actions.
- Never store OTP codes. Rate-limit OTP start/verify by lawful combinations of phone keyed hash, IP, user/device, and time; use generic anti-enumeration responses, cooldowns, attempt limits, spend alerts, and caps.
- Never hardcode credentials or production secrets. Do not put secrets, private keys, server tokens, or unrestricted provider keys in mobile bundles, Next.js public variables, source, images, logs, or fixtures.
- Use strict allow-list DTOs, semantic validation, parameterized data access, safe output/link handling, request-size limits, and stable non-sensitive errors.
- Media stays private in quarantine until actual bytes/type/dimensions are validated, images are safely decoded/re-encoded, metadata is stripped, and thumbnails are produced. Reject SVG, archives, executables, and user video in MVP.
- Phone, exact address/location, memberships, RSVP identity, reports, blocks, push tokens, and verification evidence are private by default. Public directory contacts require source and approved consent/verification policy.
- Do not log OTPs, full phone numbers, access/refresh tokens, push tokens, signed URLs, private evidence, message payloads, or unnecessary full IP addresses. Test redaction.
- Administrative/moderation/verification/security actions require actor, scope, target, reason, timestamp, correlation ID, and append-only audit.
- Account deletion disables access immediately, revokes sessions/devices, stops notifications, and starts documented deletion/anonymization. Retention exceptions must be purpose-limited, access-restricted, and time-bounded.
- Keep production data out of local/CI/staging. Use synthetic data and provider test numbers.
- Inventory subprocessors and obtain applicable Indian privacy, intermediary, child-access, DLT, retention, and grievance legal review before public launch.
- Security fixes stay within user-approved scope unless immediate data-loss/exposure prevention requires stopping and asking.

## Zero-cost preview security

- Firebase configured test numbers and static test codes are preview credentials. Keep them out of source, mobile bundles, screenshots, logs, and shared documents; store them in provider configuration and distribute privately to named testers.
- Preview authentication must say it does not verify a real phone number.
- Do not attach payment methods or enable metered overage on preview providers.
- Render/Neon preview data may be processed in Singapore. Use synthetic or minimal named-tester data until cross-border processing, provider terms, retention, and subprocessors are reviewed.
- Free hosting does not lower authorization, upload-validation, secret-management, privacy, or redaction requirements.
- Do not expose Critical alerts, real verification badges, or public self-registration in the zero-cost preview.