# Kiro steering-file plan

The initial steering files are active planning controls, not application implementation.

| File | Inclusion | Purpose |
|---|---|---|
| `.kiro/steering/product.md` | Always | Product promise, Phase 1 boundary, no monetization/future modules, village semantics, trust rules |
| `.kiro/steering/architecture.md` | Always | Required stack, modular-monolith boundaries, PostgreSQL/outbox/media/API rules, rejected premature infrastructure |
| `.kiro/steering/security-privacy.md` | Always | Server authorization, OTP abuse, secrets, upload safety, private defaults, audit, deletion, Indian review |
| `.kiro/steering/coding.md` | Matching C#/TypeScript/config files | Maintainability, validation, async/bounds, DTO/OpenAPI, logging, testing, migrations |
| `.kiro/steering/ux-accessibility.md` | Matching files under `apps/` | Reference visual tokens, MVP navigation, localization, low-data, accessible interactions and states |

## Maintenance rules

- Keep steering concise and normative. Put rationale and alternatives in ADRs/design docs.
- Change a steering rule only with the corresponding approved product/architecture/security decision.
- If an approved decision conflicts, update the ADR/spec and steering in the same change.
- Do not duplicate entire design documents in steering.
- Add module-specific conditional steering only after a repeated implementation need appears.
- Revisit the files after pilot stabilization and before Phase 2. Remove obsolete constraints rather than accumulating exceptions.

## Possible future conditional files

Do not create these yet:

- `database-migrations.md` if migration reviews need a repeatable checklist.
- `api-contracts.md` if OpenAPI review conventions outgrow coding steering.
- `localization-content.md` when additional language contributors join.
- `moderation-operations.md` when approved policy and runbooks exist.
- Phase 2/3 steering only after those specs are approved.