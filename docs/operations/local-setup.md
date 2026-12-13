# Local setup (Apple Silicon Mac)

Everything here is free. Nothing creates a cloud resource or needs an account except where marked.
Commands were written for macOS on Apple Silicon (arm64) with zsh. Items marked **verified** were run on
the development machine (Node 24.22, pnpm 12.21, .NET 10.0.403, Chrome); items marked **unverified** could
not be run there because a tool was not installed (see [Known limitations](#known-limitations)).

**Fastest path to see something:** you only need Node and pnpm for the browser demo. Jump to
[the web demo](#web-demo-verified) and skip the rest.

## 1. Prerequisites

| Tool | Needed for | Check | Install (Homebrew) |
|---|---|---|---|
| Xcode Command Line Tools | git, native builds | `xcode-select -p` | `xcode-select --install` |
| .NET SDK 10 (>= 10.0.100) | API, tests | `dotnet --version` | `brew install --cask dotnet-sdk` |
| Node.js 24 LTS | mobile, admin, api-client | `node --version` | `brew install fnm` then `fnm install 24` (see below) |
| pnpm 12 | JS workspace | `pnpm --version` | `brew install pnpm` |
| Container runtime | PostgreSQL, integration test | `docker version` | `brew install colima docker docker-compose` (free, open source) |
| PostgreSQL client tools (optional) | `psql`, `pg_dump` for manual exports | `psql --version` | `brew install libpq` then `brew link --force libpq` |
| JDK 17 (Azul Zulu) | Android build | `/usr/libexec/java_home -v 17` | `brew install --cask zulu@17` |
| Android Studio | SDK, emulator, `adb` | open the app | `brew install --cask android-studio` |
| Xcode (full app) | iOS simulator only | `xcodebuild -version` | Mac App Store (free) |

Docker Desktop also works and is free for personal use; Colima avoids its license terms. Pick one.

Node via fnm (add to `~/.zshrc`, then open a new terminal):

```sh
eval "$(fnm env --use-on-cd --shell zsh)"
```

The repository pins Node in `.node-version`; `cd` into the repo and run `fnm use`.

Android environment (add to `~/.zshrc` after installing Android Studio and its SDK; see
[android-apk.md](android-apk.md) for the SDK components):

```sh
export JAVA_HOME=/Library/Java/JavaVirtualMachines/zulu-17.jdk/Contents/Home
export ANDROID_HOME=$HOME/Library/Android/sdk
export PATH=$PATH:$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools
```

## 2. Clone and install

```sh
git clone https://github.com/lokeshvenkat17/Villora.git
cd Villora
dotnet tool restore                 # installs the pinned dotnet-ef into this repo only
pnpm install --frozen-lockfile      # installs exactly what pnpm-lock.yaml records (verified)
```

pnpm refuses packages published less than a day ago (its default release-age policy is left on). If a
new dependency is rejected for that reason, pin the previous release; do not add
`minimumReleaseAgeExclude` entries. If pnpm reports ignored dependency build scripts, review each one and
decide in `allowBuilds` in `pnpm-workspace.yaml`.

## Web demo (verified)

The resident app (`apps/mobile`, Expo + React Native Web) runs in a browser. It uses fictional sample data
and works with no server. Details and limits: [web-demo.md](web-demo.md).

```sh
pnpm demo                 # generates the API client types, then starts Expo web at http://localhost:8081
```

Open <http://localhost:8081>. In this development mode the app also checks the .NET API if one is running
at `http://localhost:5080` (start it with `dotnet run --project services/api/src/Villora.Api`); the About
screen shows whether it is reachable. The demo behaves the same with the API stopped.

A static build, the thing you would later host:

```sh
pnpm demo:build           # writes apps/mobile/dist (single-page build plus a 404.html fallback)
pnpm demo:serve           # serves it at http://localhost:8081 (loopback only, SPA fallback)
```

Automated browser check (needs Google Chrome; run the static server first, in another terminal):

```sh
pnpm --filter @villora/mobile smoke desktop     # also: mobile (390x844 viewport)
```

## 3. Backend (verified)

```sh
dotnet build services/api/Villora.slnx
dotnet test --solution services/api/Villora.slnx
dotnet format services/api/Villora.slnx --verify-no-changes
```

Building regenerates `contracts/openapi/villora-v1.json`. If `git diff contracts/openapi` is non-empty
after a build you changed the API contract; review and commit it deliberately.

Run the API (no database needed for `live`; `ready` returns 503 until a database is configured):

```sh
dotnet run --project services/api/src/Villora.Api
curl -i http://localhost:5080/api/v1/health/live
curl -i http://localhost:5080/api/v1/health/ready
```

## 4. Local PostgreSQL 19

Use PostgreSQL **19** everywhere (local, Testcontainers in CI, Neon). Two free options:

- **Native (verified):** `brew install postgresql@19`, start it with
  `pg_ctl -D /opt/homebrew/var/postgresql@19 start` (or `brew services start postgresql@19` to start at login),
  then `createdb villora`. See [importing](ap-geography/importing.md) for the connection string.
- **Container (unverified: needs a container runtime):**

```sh
colima start                                   # skip if using Docker Desktop
cp infra/compose/.env.example infra/compose/.env
# edit infra/compose/.env and set a local-only POSTGRES_PASSWORD
docker compose -f infra/compose/compose.yaml --env-file infra/compose/.env up -d
```

Give the API the connection string through user-secrets (never a committed file):

```sh
dotnet user-secrets --project services/api/src/Villora.Api set \
  "ConnectionStrings:Villora" "Host=localhost;Port=5432;Database=villora;Username=villora;Password=<your local password>"
```

Apply migrations (the only way they run; the API never migrates on startup):

```sh
DOTNET_ENVIRONMENT=Development dotnet run --project services/api/src/Villora.Api -- migrate
```

Add a migration with `dotnet ef migrations add <Name> --project services/api/src/Villora.Api`.

Testcontainers with Colima needs the socket exported before `dotnet test`:

```sh
export DOCKER_HOST=unix://$HOME/.colima/default/docker.sock
export TESTCONTAINERS_DOCKER_SOCKET_OVERRIDE=/var/run/docker.sock
```

Without a container runtime you can point the PostgreSQL tests at the native server instead. Each test
creates its own `villora_test_<id>` database and drops it afterwards (the role needs `CREATEDB`):

```sh
VILLORA_TEST_POSTGRES="Host=localhost;Port=5432;Database=postgres;Username=$USER" dotnet test services/api/Villora.slnx
```

With neither, the PostgreSQL tests are skipped locally. In CI (`CI=true`) they fail instead of skipping.

## 5. TypeScript (verified)

```sh
pnpm gen:api-client     # contracts/openapi/villora-v1.json -> packages/api-client/src/generated
pnpm lint
pnpm typecheck
pnpm test               # 87 Jest tests in apps/mobile
pnpm format:check
pnpm build:admin        # static export to apps/admin/out
```

Run the apps:

```sh
pnpm --filter @villora/mobile start          # Metro; press w (web), a (Android), i (iOS simulator)
pnpm --filter @villora/admin dev             # http://localhost:3000/admin
```

The admin console is a static shell only. It is not the resident app and has no features yet.

Expo Go is not the target: later slices need native modules. Use a development build (see
[android-apk.md](android-apk.md)).

## 6. iOS (simulator only, unverified)

Install full Xcode, open it once to accept the license and install a simulator runtime, then:

```sh
pnpm --filter @villora/mobile ios
```

No device or App Store distribution is possible at ₹0 (ADR 0007).

## Known limitations

- `migrate`, the geography import and the PostgreSQL integration tests (via `VILLORA_TEST_POSTGRES`) have run
  against native PostgreSQL 19. Not run on the development machine: the Testcontainers path (no container
  runtime; CI runs it), the Android build, install and launch (no JDK or Android SDK), and the iOS simulator.
  **No APK has been built.**
- `nodeLinker: hoisted` works for the web build and tests; it is untested for a native Android build.
- ESLint is pinned to 9.x (pnpm reports it as deprecated in favour of 10.x). `eslint-config-expo` and
  `eslint-config-next` define the supported range; revisit when both support 10.
- `openapi-typescript` 7.13 declares TypeScript `^5` as a peer; the workspace uses 6.0. Generation and type
  checking work. Revisit when it widens the range.
- Demo content, accounts and interactions are simulated (see [web-demo.md](web-demo.md)).
- Telugu strings and sample content were written by an AI assistant and have **not** had a human Telugu
  review (D22 assigns that review to the product owner).
- Cloud deployment (Render, Neon), Firebase, EAS accounts, and Expo push are not configured.
