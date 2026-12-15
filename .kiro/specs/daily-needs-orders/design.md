# Daily Needs orders: design

## Module

New module `Villora.Modules.Commerce` with schema `commerce` ([ADR 0009](../../../docs/phase-0/adr/0009-commerce-module.md)). It references only the shared kernel, like the other modules. HTTP endpoints and role checks live in `Villora.Api`. It links to Identity users and Geography villages and sub-districts by ID only.

## Data

All money is stored as whole **paise** (`bigint`). The commission rate is stored in **basis points** (500 = 5%).

| Table | Key fields |
|---|---|
| `sellers` | user (unique), shop name, village, sub-district (mandal), commission rate, status (active or suspended) |
| `delivery_agents` | user (unique), display name, sub-district served, status |
| `products` | seller, name, unit, category, price, available, version |
| `orders` | customer, seller, delivery village, status, subtotal, commission rate (snapshot), commission (set on delivery), agent, address, contact phone, note, payment method, amount collected, idempotency key (unique per customer), timestamps, version |
| `order_items` | order, product, name, unit and unit price (snapshots), quantity, line total |
| `order_events` | order, status, actor, time, note (append-only history) |

## Order lifecycle

```mermaid
stateDiagram-v2
  [*] --> placed: customer orders
  placed --> cancelled: customer cancels
  placed --> rejected: seller rejects (reason)
  placed --> accepted: seller accepts
  accepted --> out_for_delivery: agent in the mandal claims it
  out_for_delivery --> delivered: agent records cash/UPI and the amount
```

Every transition checks the actor's role and scope on the server, uses the order's version to refuse stale or concurrent changes (`409 order_changed`), and appends an `order_events` row in the same transaction.

## Who can do what

| Action | Allowed |
|---|---|
| Browse sellers and products | Anyone, for villages in the published mandals |
| Place, list, view, cancel orders | The signed-in customer, own orders only |
| Manage products, see shop orders, accept or reject | The signed-in user with an active seller record, own shop only |
| See available orders, claim, deliver | The signed-in user with an active agent record, own mandal and own claimed orders only |
| Create sellers and agents, set commission, report | Operator command line (`commerce ...`), audited |

## API (under `/api/v1`)

- **Public:** `GET daily-needs/sellers?villageId=`, `GET daily-needs/sellers/{id}/products`
- **Customer:** `POST orders` (needs `Idempotency-Key`), `GET orders`, `GET orders/{id}`, `POST orders/{id}/cancel`
- **Seller:** `GET seller/me`, `GET|POST seller/products`, `PUT seller/products/{id}`, `GET seller/orders`, `POST seller/orders/{id}/accept`, `POST seller/orders/{id}/reject`
- **Agent:** `GET agent/me`, `GET agent/orders/available`, `GET agent/orders`, `POST agent/orders/{id}/claim`, `POST agent/orders/{id}/deliver`

Sessions come from [ADR 0008](../../../docs/phase-0/adr/0008-opaque-server-side-sessions.md): cookies and CSRF in the browser, bearer keys on Android. A missing role is `403 not_a_seller` or `403 not_an_agent`. Orders outside the caller's scope are `404`.

## App

- Home gets colourful quick-action tiles, with **Daily Needs** first. My Orders, Seller and Delivery entries are under More.
- **Seller** and **Delivery** each have their own sign-in screen. Both use the same phone sign-in, and each opens its own dashboard.
- **Web** uses cookies served from the API's own address. During `pnpm demo` the Metro dev server forwards `/api` to the API, so cookies stay same-origin.
- **Android** keeps the refresh key in Expo SecureStore and the access key in memory, and talks to the API at `EXPO_PUBLIC_API_BASE_URL`.
