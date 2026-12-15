# Villora product guardrails

- Villora is a configurable provisional brand for a multilingual, mobile-first village community platform in India.
- Optimize for a resident understanding what is happening in the selected village and what action they can take within one minute.
- Community notices, events, discussions, and verified local information stay visible on Home alongside Daily Needs; Daily Needs is the primary income feature (owner decision 2026-12-15).
- A user may live outside every village they follow. Never infer or claim residence from a phone number, membership, or selected village.
- The selected village controls presentation context only. It never proves authorization.
- **Daily Needs (approved 2026-12-15, spec `.kiro/specs/daily-needs-orders`):** registered sellers list products; signed-in customers place order requests; registered delivery agents deliver, collect cash or UPI in person and record the payment; Villora earns a per-seller commission. Pilot scope: Narayanavanam and Nagari mandals only. No in-app payment gateway, no stored card/UPI credentials, no online pharmacy, no live tracking.
- Phase 1 still excludes: in-app payments, ads, sponsored placement, subscriptions, premium membership, jobs/services listings, rentals, property, group buying, matchmaking, polls, lost and found, voice search and live tracking. Chat, voice and video calls are planned for a later phase and need their own spec (moderation, reporting, privacy and relay cost first).
- Do not add future-phase tables, endpoints, navigation destinations, teaser tiles, or abstractions without an approved spec.
- The MVP navigation is Home, Community, Create, Notifications, and More. Daily Needs is reached from Home and More; seller and delivery-agent portals have their own sign-in entry under More.
- Every feature ships on web and Android together; do not defer the Android side.
- Telugu and English are launch UI languages. Keep language/state/region behavior extensible and do not hardcode Telugu-specific business rules.
- Verification badges require an operational verification record with evidence, reviewer, scope, validity, and revocation. Never implement a decorative boolean badge.
- Critical alerts are distinct from ordinary posts and require narrow permission, source, expiry, and audit.
- Use chronological/priority feed rules rather than opaque engagement ranking.
- No engagement dark patterns, forced contacts access or automatic notification opt-in. Monetization is limited to the approved Daily Needs commission.
- Before implementing a major feature, update/approve requirements, design, tasks, security/accessibility checks, and external dependencies.
- Current unresolved decisions are in `docs/phase-0/decisions-required.md`. Do not silently choose a Blocking item.

## Current preview limits

- The authorized deployment is a closed ₹0 preview for 1–3 manually curated villages and named adult testers.
- Use approved contributors for posts and assigned organizers for events.
- Fictional demo villages were removed on 2026-12-15; the app shows only the published real mandals. Keep a Preview label while sign-in uses test numbers. Do not show a real Verified badge.
- Exclude Critical alerts and dependable scheduled reminders while free compute can sleep.
- Authentication uses configured test phone numbers and does not verify a real phone. Label it clearly.
- Direct-distribute Android builds. Do not present the preview as a public app-store launch, production service, or emergency channel.
- When a free quota is reached, stop the affected capability rather than spend money.