# Daily Needs orders: tasks

| Step | Work | Status and evidence |
|---|---|---|
| [x] 1. Decision | Owner approval, product guardrails, [requirements](requirements.md), [design](design.md), ADR 0009 | Approved 2026-12-15 |
| [x] 2. Data and rules | `commerce` schema, migration `AddDailyNeedsCommerce`, `CommerceService` (prices from server, idempotent placement, state machine with versions, one-winner claim, amount check, commission) | `DailyNeedsTests` (HTTP + PostgreSQL) |
| [x] 3. API | Public catalog, customer orders, seller and agent endpoints with role and scope checks; `commerce add-seller / add-agent / report` | OpenAPI regenerated; role, scope and validation tests |
| [x] 4. Web app | Fictional villages and Demo label removed; LGD mandal → village picker; vibrant Home tiles; shops, cart, checkout, My orders; separate Seller and Delivery portals; English and Telugu | `scripts/smoke/connected-flow.mjs`: 15/15 in headless Chrome (order placed → accepted → delivered with UPI) |
| [~] 5. Android | Same screens; SecureStore session; APK built in GitHub Actions with the API address as an input | Build run in Actions; **install and use on a phone not yet verified** |
| [ ] 6. Before real orders | Legal gates in [requirements](requirements.md#gates-before-taking-real-orders-owner-actions-not-code), retention for addresses and phones, seller/agent agreements, a hosted HTTPS API | Owner |
| [ ] 7. Later | Admin screen for partners and commission, settlement records, notifications to sellers and agents | Needs its own spec slice |
