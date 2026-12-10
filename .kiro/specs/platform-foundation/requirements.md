# Platform foundation requirements (Phase 1A)

**Status:** Approved by the product owner for implementation (Phase 1A)  
**Parent spec:** #[[file:../villora-foundation/requirements.md]] (R1, R2, R7, R18, R19, R20, R22 constrain this slice)  
**Parent tasks covered:** `villora-foundation` 1.1–1.8, the Android APK path, and the 1.9–1.11 items listed under Out of scope

## Scope

An executable, verifiable foundation with no product feature, no feature placeholder, no cloud resource, and no spend. It establishes the monorepo, the .NET modular-monolith skeleton, the persistence and migration authority, the HTTP conventions, the contract pipeline, CI, and a reproducible path to an installable Android APK.

## Out of scope (deferred, not decided here)

- Brand profiles, design tokens, and localization infrastructure (parent 1.9, 1.10).
- Render/Neon deployment, object storage, MinIO, provider fakes (1.5, 1.11).
- Authentication, the token model (provider token vs Villora session), staff authentication (D8), analytics.
- OpenTelemetry instrumentation and metrics (rest of 1.7), rate limiting, container image, container scan.
- Any entity, table, migration, endpoint other than health, or product screen.

## Requirements

### P1. Repository layout

1. The repository shall follow the approved layout: `apps/`, `services/api/`, `packages/`, `contracts/`, `infra/`.
2. TypeScript projects shall use pnpm workspaces. Nx and Turborepo shall not be used.
3. The repository shall contain no commerce, messaging, or other Phase 2/3 placeholder.

### P2. Backend structure and boundaries

1. The solution shall contain `Villora.Api`, `Villora.SharedKernel`, and exactly the 12 approved module projects.
2. A module shall reference only the shared kernel. Modules shall not reference each other or the API.
3. The shared kernel shall contain only IDs, time, result/error primitives, actor context, pagination, and domain-event contracts, with no package or framework references.
4. Architecture tests shall fail the build when any rule above is violated, when a second DbContext appears, or when a module references the PostgreSQL provider.
5. Mobile and admin projects shall not depend on database or server SDK packages.

### P3. Persistence and migrations

1. There shall be one `DbContext` and one migration authority, in the composition root, applying entity configurations from module assemblies.
2. Migrations shall run only through an explicit command, never on API startup.
3. The API shall start and report not-ready when no connection string is configured.
4. Local development shall use PostgreSQL in Docker Compose bound to loopback, with no committed credential.

### P4. HTTP conventions

1. Endpoints shall live under `/api/v1`.
2. `GET /api/v1/health/live` shall report process liveness without touching dependencies. `GET /api/v1/health/ready` shall report 503 when required configuration or the database is unavailable, without naming the failing dependency.
3. Every error response shall be RFC 9457 `application/problem+json` with a stable `code` and a `traceId` equal to the correlation ID. Unhandled exceptions shall produce a generic 500 with no exception text, type, or stack trace.
4. The API shall accept a well-formed `X-Correlation-Id`, replace a malformed one, and return it on every response.
5. API responses shall default to `Cache-Control: no-store` and `X-Content-Type-Options: nosniff`. Request bodies shall be limited to 1 MiB.

### P5. Redacted structured logging

1. Logs shall be single-line JSON with timestamp, level, category, event ID, correlation ID, and message.
2. Property values whose key suggests a secret or personal datum, and message text matching phone, bearer/JWT, signed-URL query, or IPv4 shapes, shall be redacted.
3. Request logs shall record method, route template, status, and duration only: no raw path, query, header, body, or client address.
4. Log output shall never include stack traces.

### P6. Contract pipeline

1. The API build shall generate an OpenAPI document into `contracts/openapi/villora-v1.json`, committed and deterministic.
2. CI shall fail when the committed document differs from the generated one, and on pull requests shall fail on breaking changes against the base branch.
3. The TypeScript client types shall be generated from that document with no handwritten DTOs.

### P7. Continuous integration

1. CI shall run format, lint, type check, build, unit, integration (real PostgreSQL), and architecture tests.
2. CI shall run dependency vulnerability checks (NuGet and pnpm) and secret scanning.
3. Third-party actions shall be pinned by commit SHA. Dependency restores shall be reproducible: NuGet lock files in locked mode, pnpm frozen lockfile.
4. CI shall not require payment, a paid runner, a deployment, or a cloud account.

### P8. Mobile and Android APK

1. The mobile app shall be an Expo + React Native + TypeScript + Expo Router app containing only a diagnostic root screen.
2. Application identity (name, identifiers, scheme) shall be build-time configuration (ADR 0006).
3. The documentation shall distinguish an Expo development build from a standalone installable APK and give a zero-account command path for the APK.
4. No document or report shall claim that an APK exists until one has been built and installed on a device or emulator.
5. iOS shall remain buildable by the shared codebase and be tested on the simulator only.

### P9. Admin shell

1. The admin app shall be a Next.js TypeScript static export (`output: 'export'`) with no server runtime, no database access, and no feature.

### P10. Documentation

1. A clean Apple Silicon Mac checkout shall be able to follow the setup documentation with exact prerequisites and commands, and the documentation shall state known limitations.
