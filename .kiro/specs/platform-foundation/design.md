# Platform foundation design (Phase 1A)

**Requirements:** #[[file:requirements.md]]  
**Architecture:** #[[file:../../../docs/phase-0/architecture.md]]

## Decisions made in this slice

| Decision | Choice | Reason / revisit |
|---|---|---|
| DbContext location | `Villora.Api/Persistence` (composition root); it applies `IEntityTypeConfiguration` from each module assembly via `ModuleCatalog`. | Modules cannot reference the API, and a separate persistence project would cycle with module configurations. **How module application services obtain the context is deferred to the first module with persistence (Phase 1B).** |
| Migration command | `dotnet run --project services/api/src/Villora.Api -- migrate`, handled before the web host is built. `dotnet-ef` is pinned as a local tool for `migrations add`. | Satisfies "controlled release step, not on startup". No migration exists yet because no entity exists. |
| History table schema | Default (`public`). | No module schema is defined until tables exist. Schema constants come with the first tables. The unassigned owner of the `authorization` schema (domain-model.md) stays open. |
| Module marker | One `public static class <Module>Module` with a `Name` constant per module. | Gives the catalog and tests a real type per assembly without inventing behavior. |
| Health routes | `/api/v1/health/live` and `/ready`. `/startup` is deferred. | architecture.md names `/health/*`; the owner asked for `/api/v1` health. `/startup` needs migration-version knowledge from the deployment slice. |
| Error `traceId` | The correlation ID, not the W3C trace ID. | api-contract.md shows one `traceId`; the correlation ID is what support receives and what logs carry. |
| Problem `type` URI | `Problems:TypeBaseUri`, default `https://docs.example.invalid/problems/`. | The contract uses a placeholder host. Replace when a documentation host exists. |
| Logging | Custom `ConsoleFormatter` (`villora-json`) with `SensitiveDataRedactor`. | No new dependency. Redaction is defense in depth: callers must still not log sensitive data. |
| Test runner | xunit.v3 on Microsoft.Testing.Platform, enabled in `global.json`. | VSTest mode is unsupported with xunit.v3 on the .NET 10 SDK. Use `dotnet test --solution`. |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` plus build-time generation (`Microsoft.Extensions.ApiDescription.Server`). | First-party, no third-party generator. Output `contracts/openapi/villora-v1.json` (file names allow no dots). |
| TypeScript client | `openapi-typescript` (types) + `openapi-fetch` (runtime), both MIT. Output is gitignored and regenerated. | Small, no code generation of DTO classes, no handwritten fork. |
| pnpm linker | `nodeLinker: hoisted` in `pnpm-workspace.yaml`. | Expo's documented fallback; reduces React Native resolution risk. Revisit with real native dependencies. |
| TypeScript | 6.0.x, not 7.x. | `typescript-eslint` and `openapi-typescript` currently reject TypeScript 7. Revisit when they support it. |
| ESLint | 9.x, not 10.x. | `eslint-config-expo` plugin ecosystem; 9 is accepted by every config in use. |
| Android identifier | `io.github.lokeshvenkat17.villora` | No owned domain (ADR 0007). Owner may change before any store release. |
| Mobile dev client | `expo-dev-client` is a dependency. | Needed for the development-build path; also present in release builds (the launcher is inactive there). Revisit if APK size matters. |
| Standalone APK | Local Gradle `assembleRelease` after `expo prebuild` (no account), or EAS `preview` profile (needs a free Expo account). | See docs/operations/android-apk.md. |

## Structure

```text
services/api/
  Villora.slnx, Directory.Build.props, Directory.Packages.props (central versions, lock files)
  src/Villora.Api              # composition root: pipeline, health, logging, persistence, migrate
  src/Villora.SharedKernel     # allow-listed primitives only
  src/Villora.Modules.<12>     # marker only until a feature slice adds behavior
  tests/Villora.{Unit,Integration,Architecture}Tests
apps/mobile  (Expo)     apps/admin  (Next static export)
packages/api-client     packages/tooling
contracts/openapi       infra/compose
```

## HTTP pipeline order

`CorrelationId -> ApiResponseHeaders -> SafeRequestLogging -> ExceptionHandler -> StatusCodePages -> endpoints`.
Request logging wraps the exception handler so the logged status is the final one.

## Correctness properties

1. A malformed correlation header never reaches a response header or a log.
2. An unhandled exception never changes the response body beyond generic Problem Details.
3. No module compiles against another module, the API, or the PostgreSQL provider.
4. Readiness never reveals which dependency failed or any connection detail.
5. The committed OpenAPI file equals the generated one at every merged commit.

## Security and accessibility review notes

- No authentication exists yet; the only endpoints are unauthenticated health checks that return fixed strings.
- The admin and mobile screens contain diagnostic text only. Hard-coded English in them is a known gap until the localization slice (1.10) and is not product copy.
- Mobile text is 16 px or larger, uses the reference colors (contrast of `#123A2B` on `#F7FBF4` is well above 7:1), and the title has the header role. TalkBack/VoiceOver review is not done because no real screen exists.
