# Local sign-in (task 2)

Sign-in on your own machine with the **local fake provider**. It sends no SMS and verifies no real phone: it accepts a synthetic number and code that exist only in your user-secrets. It runs only in Development; the API refuses to start if it is enabled anywhere else. Sessions follow [ADR 0008](../phase-0/adr/0008-opaque-server-side-sessions.md).

## One-time setup

Run from the repository root with local PostgreSQL 19 running (see [local setup](local-setup.md)).

```sh
P=services/api/src/Villora.Api
dotnet user-secrets --project $P set "ConnectionStrings:Villora" "Host=localhost;Port=5432;Database=villora;Username=$USER"
dotnet user-secrets --project $P set "Identity:TokenHashKey" "$(openssl rand -base64 32)"
# Your synthetic persona. Pick any 10-digit number starting 6-9 and any code; keep them out of Git and chats.
dotnet user-secrets --project $P set "Identity:LocalFake:Personas:0:Phone" "<synthetic number>"
dotnet user-secrets --project $P set "Identity:LocalFake:Personas:0:Code" "<synthetic code>"
dotnet user-secrets --project $P set "Identity:LocalFake:Personas:0:Subject" "owner"

# Create the identity and audit tables, then allow the persona to sign in (an audit event is written).
ConnectionStrings__Villora="Host=localhost;Port=5432;Database=villora;Username=$USER" dotnet run --project $P -- migrate
ConnectionStrings__Villora="Host=localhost;Port=5432;Database=villora;Username=$USER" dotnet run --project $P -- \
  identity enroll --subject owner --display-name "<your name>" --operator "<your name>" --reason "Local owner account"
```

Nothing is created for a number that is not enrolled. To turn an account off (all its sessions end immediately):
`identity disable --user <user id> --operator <name> --reason <text>` with the same connection string.

## Run the demo

```sh
EXPO_PUBLIC_API_BASE_URL=http://localhost:5080 pnpm --filter @villora/mobile web:export   # rebuild after app changes
dotnet run --project services/api/src/Villora.Api
```

Open **http://localhost:5080** in Chrome, go to **More → Sign in (preview)**, enter the number, then the code. The API serves the app from its own address because browser session cookies are never sent across origins. The Expo dev server (port 8081) still runs the demo, but its sign-in screen explains that sign-in needs port 5080.

Limits you may notice: one code request per number per minute and three per hour, five wrong codes then a 15-minute pause. Restarting the API resets these (they are in memory) and asks the browser for a new CSRF token automatically.

## Check it

```sh
SIGNIN_PHONE=<synthetic number> SIGNIN_CODE=<synthetic code> node apps/mobile/scripts/smoke/sign-in-flow.mjs
```

Ten browser checks: preview notice, invalid number, wrong code, sign-in, cookies hidden from JavaScript, reload keeps the session, sign-out. The API's HTTP and PostgreSQL tests are in `services/api/tests/Villora.IntegrationTests/Identity`.

## Not built yet

- Android: the API's native transport (bearer keys) is built and tested, but the app does not yet store keys in Expo SecureStore, so sign-in is browser-only.
- Firebase test phone numbers for the hosted preview.
- Villages, memberships and roles for the signed-in account (tasks 4–5).
