# Architecture decision records

ADRs 0001–0008 are **Accepted**. The product owner approved ADRs 0001–0006 and accepted the explicit ₹0 deployment constraint recorded by ADR 0007 on 31 October 2026.

| ADR | Decision |
|---|---|
| [0001](0001-modular-monolith.md) | ASP.NET Core modular monolith |
| [0002](0002-postgresql-module-schemas.md) | One PostgreSQL database, module schemas, one DbContext/migration authority |
| [0003](0003-managed-otp-boundary.md) | Managed OTP with provider-neutral internal identity boundary |
| [0004](0004-quarantined-direct-image-uploads.md) | Signed direct image upload to private quarantine |
| [0005](0005-postgresql-transactional-outbox.md) | PostgreSQL transactional outbox for notifications/jobs |
| [0006](0006-configurable-brand-boundary.md) | Runtime-safe branding plus build-time mobile brand profiles |
| [0007](0007-zero-cost-preview-deployment.md) | Accepted hard-capped ₹0 closed-preview deployment |
| [0008](0008-opaque-server-side-sessions.md) | Opaque server-side session keys (amends ADR 0003's session credential; accepted 15 December 2026) |

All accepted decisions are historical records. If a decision changes, create a superseding ADR rather than rewriting its accepted rationale.