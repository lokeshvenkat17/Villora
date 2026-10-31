# ADR 0006: Separate runtime branding from build-time mobile identity

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner

## Context

Villora is a provisional name and branding must be configurable. Some values can safely change at runtime, while mobile package IDs, signing, universal/app links, push credentials, icons, splash assets, and store listings are tied to a built/released app. Pretending all branding is runtime-configurable would create fragile white-label tenancy and security mistakes.

## Decision

Define validated brand profiles.

Runtime-safe configuration may include display name, wordmark/logo URLs or bundled variants, design tokens within contrast constraints, support contact, legal links, and approved copy. Cache it with a safe fallback.

Build-time profiles own iOS bundle ID, Android application ID, signing, associated/deep-link domains, push credentials, icons/splash where native packaging requires them, store metadata, and provider app identifiers.

The codebase has one product deployment model in Phase 1, not multi-tenant per-village white labeling. User-facing strings reference semantic brand keys rather than hardcoded Villora/GramaSetu text.

## Consequences

### Positive

- Product can be renamed without invasive source changes.
- Mobile/platform security identities remain explicit and reviewable.
- Design accessibility constraints can validate configured themes.

### Negative

- Some brand changes require a new app build/store release.
- Asset/config validation and fallback are required.
- Full simultaneous white-label distribution is not provided.

## Rejected alternatives

- **Hardcode Villora:** conflicts with provisional brand requirement.
- **Everything remote at runtime:** impossible or unsafe for package/signing/link/push identity.
- **Multi-tenant white-label SaaS now:** adds tenancy, config, support, analytics, and release complexity absent from MVP.

## Guardrails

Do not allow remote branding to alter authorization, retention, upload limits, provider endpoints, executable code, or security policy. Theme overrides must retain semantic contrast and accessible focus.