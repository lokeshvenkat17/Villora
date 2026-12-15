# Daily Needs orders: requirements

Status: **Approved by the product owner on 2026-12-15.** Pilot scope: Narayanavanam (LGD 5400) and Nagari (LGD 5406) mandals. Read with [design](design.md) and [tasks](tasks.md).

## Business model

Registered **sellers** list products. Signed-in **customers** place order requests. Registered **delivery agents** deliver the goods, collect payment in person (cash or UPI to the agreed account) and record it in the app. Villora earns a **commission** on each delivered order, at a rate set per seller. There is no payment gateway, and Villora never stores card, UPI or bank credentials.

## Requirements

| ID | Need | Acceptance |
|---|---|---|
| DN1 | Customers find what they can buy | A signed-in or anonymous visitor who has chosen a village sees active sellers in that village's mandal and their available products with name, unit and price in rupees. Nothing outside the published mandals appears. |
| DN2 | Customers order | A signed-in customer chooses one seller, 1–30 products with quantity 1–99 each, a delivery address (max 300 characters), a contact phone and an optional note. The server recomputes prices from current products; the client total is never trusted. Retrying the same request (same `Idempotency-Key`) never creates a second order. At most 5 open orders per customer. |
| DN3 | Customers follow and cancel | Customers see their own orders and the status history. They can cancel only before the seller accepts. |
| DN4 | Sellers manage their shop | A seller signs in from the separate Seller entry, adds and edits products (name, unit, price, category, availability) and sees incoming orders for their shop only. They accept or reject (with a reason) each placed order. |
| DN5 | Agents deliver | A delivery agent signs in from the separate Delivery entry, sees accepted, unassigned orders in their own mandal, claims one (only one agent can win), and marks it delivered with the payment method (cash or UPI) and the amount collected, which must equal the order total. |
| DN6 | Villora earns commission | On delivery the server records the commission, `round(subtotal × seller rate)`, and keeps the seller's rate as it was when the order was placed. An operator report lists delivered orders, totals and commission per seller for a date range. |
| DN7 | Privacy | The address and contact phone are visible only to the customer, the order's seller and the assigned agent. They never appear in logs, audit reasons or public reads. Seller and agent records are created by an operator, never by self-registration. |
| DN8 | Same on web and Android | Every customer, seller and agent screen works in the browser and in the Android app. |
| DN9 | Honest status | Pending actions show as pending until the server confirms. Each screen has loading, empty, error and retry states. Prices are shown in rupees with the server's figures. |

## Out of scope for this phase

In-app payments, refunds through Villora, delivery fees, live location tracking, ratings, coupons and ads. The online sale of medicines is excluded. Chat, voice and video calls come in a later phase with their own spec.

## Gates before taking real orders (owner actions, not code)

These are legal and operational checks, not legal advice:
- E-commerce obligations under the Consumer Protection (E-Commerce) Rules, 2020: seller details, grievance officer, refund and cancellation policy.
- GST registration and TCS for an e-commerce operator that collects payment through its agents.
- FSSAI registration of food sellers.
- A written agreement with sellers and agents covering commission, cash handling and settlement.
- Retention period for addresses and phone numbers.

Until then, the app runs only locally and in the closed preview with synthetic data.
