# Villora product guardrails

- Villora is a configurable provisional brand for a multilingual, mobile-first village community platform in India.
- Optimize for a resident understanding what is happening in the selected village and what action they can take within one minute.
- Community notices, events, discussions, and verified local information take precedence over commerce or promotion.
- A user may live outside every village they follow. Never infer or claim residence from a phone number, membership, or selected village.
- The selected village controls presentation context only. It never proves authorization.
- Phase 1 excludes marketplaces, businesses, jobs/services listings, rentals, property, food ordering, group buying, matchmaking, listings/enquiries, orders, payments, subscriptions, commissions, ads, sponsored placement, premium membership, chat, polls, lost and found, voice search, live tracking, and video.
- Do not add future-phase tables, endpoints, navigation destinations, teaser tiles, or abstractions without an approved spec.
- The MVP navigation is Home, Community, Create, Notifications, and More unless an approved product decision changes it.
- Telugu and English are launch UI languages. Keep language/state/region behavior extensible and do not hardcode Telugu-specific business rules.
- Verification badges require an operational verification record with evidence, reviewer, scope, validity, and revocation. Never implement a decorative boolean badge.
- Critical alerts are distinct from ordinary posts and require narrow permission, source, expiry, and audit.
- Use chronological/priority feed rules rather than opaque engagement ranking.
- No engagement dark patterns, forced contacts access, automatic notification opt-in, or monetization.
- Before implementing a major feature, update/approve requirements, design, tasks, security/accessibility checks, and external dependencies.
- Current unresolved decisions are in `docs/phase-0/decisions-required.md`. Do not silently choose a Blocking item.

## Current preview limits

- The authorized deployment is a closed ₹0 preview for 1–3 manually curated villages and named adult testers.
- Use approved contributors for posts and assigned organizers for events.
- Show Demo/Preview organization labels. Do not show a real Verified badge.
- Exclude Critical alerts and dependable scheduled reminders while free compute can sleep.
- Authentication uses configured test phone numbers and does not verify a real phone. Label it clearly.
- Direct-distribute Android builds. Do not present the preview as a public app-store launch, production service, or emergency channel.
- When a free quota is reached, stop the affected capability rather than spend money.