# Running Villora locally (web and Android)

`pnpm demo` runs the real resident app (`apps/mobile`, Expo + React Native Web) against the Villora API and your local PostgreSQL 19. It has no fictional villages and no Demo label:
- villages come from the LGD reference for the **Narayanavanam** and **Nagari** mandals;
- sign-in uses the local fake provider ([local sign-in](local-sign-in.md));
- Daily Needs orders are real rows in your database.

It is still a **preview**. Sign-in uses test numbers and does not verify a real phone, so a small Preview label stays in the header.

## Run it

One-time setup: [local setup](local-setup.md) (PostgreSQL 19), [importing](ap-geography/importing.md) (geography), [local sign-in](local-sign-in.md) (personas and enrollment), then the partners below.

```sh
pnpm install --frozen-lockfile
pnpm demo                 # API on :5080 + web app on http://localhost:8081
```

The web dev server forwards `/api` to the API, so browser sign-in cookies stay on one origin. Use Chrome or Edge, which accept the API's `Secure` cookies on `http://localhost`.

## Partners (operator commands)

Sellers and delivery agents are registered by an operator, never by self-sign-up. Each needs a persona in user-secrets (`Identity:LocalFake:Personas:{n}:Phone|Code|Subject`).

```sh
export ConnectionStrings__Villora="Host=localhost;Port=5432;Database=villora;Username=$USER"
P=services/api/src/Villora.Api
dotnet run --project $P -- commerce add-seller --subject seller-narayanavanam --display-name "Shop owner" \
  --shop-name "Sri Venkateswara Kirana" --village 596289 --commission-bp 500 --operator "<you>" --reason "Pilot shop"
dotnet run --project $P -- commerce add-agent --subject agent-narayanavanam --display-name "Ravi" \
  --mandal 5400 --operator "<you>" --reason "Pilot delivery partner"
dotnet run --project $P -- commerce report --since 2026-12-01 --until 2027-01-01   # commission per shop (CSV)
```

`--village` and `--mandal` are LGD codes. Narayanavanam is 5400 and Nagari is 5406. `--commission-bp 500` means 5%.

## What to show

1. **Welcome.** Language choice, the preview scope, and "Get started".
2. **Village.** Pick a mandal (Narayanavanam or Nagari), then a village from LGD. Repeated names show their LGD code.
3. **Home.** Quick-action tiles (Daily needs, Announcements, Events, Community posts, Local info, Important contacts, My orders) and a Daily Needs banner. Announcements and events show empty states until those features have server data.
4. **Daily needs.** Shops in your mandal, products by category, the cart with rupee totals, and checkout: sign in, address and phone. Pay the delivery partner in cash or UPI.
5. **My orders.** Status and history. You can cancel until the shop accepts.
6. **More → Seller sign-in.** Seller dashboard: accept or reject orders, add or edit products. Shows the commission rate.
7. **More → Delivery partner sign-in.** Orders ready for pickup (no address until taken), take a delivery, then mark it delivered with cash or UPI.
8. **Telugu.** More → Language.

The whole path is checked in headless Chrome:

```sh
CUSTOMER_PHONE=<n> SELLER_PHONE=<n> AGENT_PHONE=<n> SIGNIN_CODE=<code> pnpm --filter @villora/mobile smoke
```

## Android

The same screens run on Android. See [android-apk.md](android-apk.md#connected-preview-apk) to build the APK in GitHub Actions and connect a phone to your computer's API over Wi-Fi (`pnpm demo -- --lan`).

## What is real and what is not yet

| Area | Status |
|---|---|
| Villages, mandals, districts (LGD, two mandals) | Real data, published with LGD attribution |
| Sign-in, sessions, sign-out | Real sessions; the **phone is not verified** (local fake provider) |
| Daily Needs: shops, products, orders, delivery, payment record, commission | Real, stored in PostgreSQL |
| Online payment | Not offered; delivery partners collect cash or UPI |
| Announcements, events, posts, village directory | No server data yet, so empty states are shown |
| Push notifications, chat, calls, video | Not built (chat, calls and video are a later phase) |

Telugu text has not been reviewed by a fluent speaker.
