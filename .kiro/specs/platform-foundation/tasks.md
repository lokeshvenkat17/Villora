# Platform foundation tasks (Phase 1A)

`[x]` means built and verified in this environment. `[~]` means written but not executable here (a prerequisite is missing); the exact owner command is in `docs/operations/`. `[ ]` means not done.

## Foundation

- [x] 1. Monorepo skeleton (`apps/`, `services/api/`, `packages/`, `contracts/`, `infra/`), pnpm workspace, root config. (P1)
- [x] 2. .NET 10 solution, `Villora.Api`, SharedKernel, 12 module projects, central package management, NuGet lock files. (P2)
- [x] 3. Architecture tests for module boundaries, SharedKernel allow-list, single DbContext, client isolation. (P2)
- [x] 4. EF Core + Npgsql, one DbContext, `migrate` command, `dotnet-ef` tool manifest, design-time factory. (P3)
- [x] 5. Docker Compose PostgreSQL file (loopback, no committed credential). (P3)
- [~] 6. Run `migrate` and the PostgreSQL integration test against a real database. Needs a container runtime. (P3, P7)
- [x] 7. `/api/v1/health/{live,ready}`, Problem Details, correlation IDs, response headers, 1 MiB body limit. (P4)
- [x] 8. Redacted JSON logging with unit tests. (P5)
- [x] 9. OpenAPI generation and committed contract. (P6)
- [x] 10. Generate TypeScript client types from the contract (`pnpm gen:api-client`); used by the mobile app's API status check. (P6)

## Clients

- [x] 11. Expo + Router + TypeScript mobile app: installs, type-checks, lints, tests, and exports for web. Grown into the demo by `resident-web-demo`. `eas.json` and `app.config.ts` present. Native (Android/iOS) build not run here. (P8)
- [x] 12. Next.js static-export admin shell: installs, type-checks, lints, and builds (`apps/admin/out`). Still no features. (P9)
- [~] 13. Android APK: `expo prebuild` verified (identifier, version, icons, splash, permissions reduced to INTERNET, debug-key signing). `assembleRelease`, install and launch **not run**: no JDK or Android SDK. **No APK exists.** (P8)

## Delivery

- [x] 14. `.gitignore`, `.editorconfig`, `.gitattributes`, Dependabot. (P7)
- [x] 14a. Config-driven CORS allowlist (`Cors:AllowedOrigins`, off by default, wildcard refused, GET only) so the browser app can call the API in development; 7 integration tests. (P4)
- [~] 15. GitHub Actions CI (backend, OpenAPI diff, web, secret scan) and manual APK workflow. Written with SHA-pinned actions; never run. Needs the first push and a committed `pnpm-lock.yaml`. (P7)
- [x] 16. Setup, APK, and project documentation. (P10)
- [x] 17. `pnpm-lock.yaml` generated and passes `pnpm install --frozen-lockfile` and pnpm's supply-chain policy. **Not committed yet** (awaiting owner approval).

## Phase 1B entry point

Identity, profile, geography, and village context (parent tasks 2.1–2.11). Start with a `villora-identity` spec. First decisions it must make: provider-token vs Villora-session model (ADR 0003), staff authentication (D8), how module services obtain the DbContext, and the first module schemas and migration.
