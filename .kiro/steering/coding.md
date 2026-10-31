---
inclusion: fileMatch
fileMatchPattern: '**/*.{cs,csproj,ts,tsx,json,yml,yaml}'
---

# Villora coding conventions

- Prefer clear domain language and small explicit functions/classes over patterns or generic frameworks.
- Keep nullable analysis and strict TypeScript enabled. Do not suppress diagnostics without a documented reason.
- Use dependency injection at real boundaries: clock, ID generation, storage, OTP/identity, push, authorization, and external HTTP.
- Do not expose EF entities from endpoints. Use request/response DTOs generated into TypeScript through OpenAPI.
- Validate syntax at the boundary and domain/state invariants in application/domain code. Database constraints enforce durable invariants where possible.
- Use async I/O and propagate cancellation for request work. Bound batch sizes, retries, concurrency, request bodies, and collection results.
- Use UTC timestamps; use injected time instead of direct system time in testable policy code.
- Return RFC 9457 problems with stable machine codes. Do not expose stack traces, provider internals, authorization detail, or personal data.
- Use structured log templates with stable event IDs and correlation. Do not interpolate secrets or sensitive fields.
- C# modules own their entity configurations/endpoints/use cases. Avoid generic repositories, service locator, static mutable state, and reflection-heavy magic.
- TypeScript clients use generated API contracts, TanStack Query for server state, semantic localization keys, and accessible reusable components.
- Query keys include village/account partition when data is scoped. Clear sensitive caches on logout/account change.
- UI must render loading, empty, stale/offline, validation, forbidden, server error, pending write, and retry states deliberately.
- Do not add a dependency until checking runtime compatibility, maintenance, license, bundle/operational cost, and whether platform features suffice.
- Add tests required by the approved task/acceptance criteria. At minimum, changed authorization, validation, persistence, contract, localization, accessibility, and weak-network behavior must be verified at the appropriate layer.
- Keep migrations additive when possible and review data/lock impact. Never rewrite an applied production migration.
- Comments explain non-obvious reasons or invariants, not syntax.