# ADR 0009: Add a Commerce module for Daily Needs orders

- **Status:** Accepted
- **Date:** 2026-12-15
- **Approved by:** Product owner (instruction to build Daily Needs orders with sellers, delivery agents and commission)
- **Amends:** [ADR 0001](0001-modular-monolith.md)'s list of twelve modules

## Context

The owner made Daily Needs orders Villora's main income feature: sellers list products, customers order, delivery agents deliver and collect cash or UPI, and Villora earns commission. None of the twelve modules owns products, orders or money. Putting them in Directory or Community would mix commercial data and rules with community features.

## Decision

Add a thirteenth module, `Villora.Modules.Commerce`, with its own `commerce` schema in the same database and DbContext (ADR 0002). It follows the same rules as the other modules: it references only the shared kernel, keeps its entity mappings in its own infrastructure folder, and leaves HTTP and role checks in `Villora.Api`.

## Consequences

- The architecture tests list thirteen approved modules.
- Commercial data (orders, addresses, phone numbers, money) sits in its own schema, so it can get its own retention and access rules.
- No payment gateway is added. Payments are recorded by delivery agents, not processed by Villora.
