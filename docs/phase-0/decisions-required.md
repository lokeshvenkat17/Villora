# Decisions and source-material resolutions

**Status:** Phase 0 decisions complete; production-only gates remain deferred  
**Decision basis:** On 31 October 2026, the product owner set a strict ₹0/$0 deployment budget and delegated cost-dependent decisions. These decisions apply to the closed preview, not a public production launch.

## Accepted zero-cost constraint

- No recurring cloud cost, usage overage, paid SMS, purchased domain, or app-store fee.
- No payment method should be attached to preview providers unless the product owner separately authorizes spending.
- If a free quota is reached, the application must suspend, disable the affected capability, or wait for reset. It must not incur a charge.
- Free-tier limitations are visible product constraints, not reliability incidents covered by an SLA.
- The preview must not be described as production-ready, a verified public service, or an emergency channel.

## Decisions taken for the preview

### D1. Preview geography and scale — Decided

**Decision:** 1–3 manually curated villages and named adult testers only. Expansion requires a quota/operations review.

**Reason:** Free compute, 1 GB database storage, test-number authentication, manual moderation, and best-effort recovery cannot support a public district or national launch safely.

### D2. Who may read village content? — Decided

**Decision:** Use option A. Active village pages, announcements, events, and directory records can be read after choosing a village. Authentication is required for posting, reacting, saving, RSVP, reporting, preferences, and administration.

**Preview qualification:** Do not publish sensitive/private village content. Public-read behavior lowers dependence on the constrained test-account pool.

### D3. Meaning of village membership — Decided

**Decision:** Use option A. Model `ResidentSelfDeclared`, `NativeAway`, and `Follower` as relationship intent. None is verified residence or authorization evidence.

Selected village remains only a presentation preference.

### D4. Posting policy — Decided for preview

**Decision:** Use option C. Only named approved contributors can publish during the closed preview. Other testers receive read and safe interaction capabilities as enabled.

**Revisit:** Evaluate general member posting only after real authentication, active moderation, and public-launch approval.

### D5. Event creation policy — Decided for preview

**Decision:** Use option B. Only assigned organizers and approved organization accounts can create events. RSVP remains available to authenticated testers.

This lets the event workflow be validated without opening an unstaffed public submission surface.

### D6. Critical alerts — Decided for preview

**Decision:** Use option C. Exclude critical/emergency alerts. Support ordinary and Important announcements with a visible statement that Villora does not replace official emergency channels.

**Revisit:** Critical alerts require verified authorities, always-on infrastructure, reliable push, audit, escalation, and legal/operational approval.

### D7. OTP selection — Decided for preview; production unresolved

**Decision:** Add option E: use Firebase configured fictional/test phone numbers only. Do not send real SMS and do not enable Blaze/pay-as-you-go billing.

- Named testers receive allowlisted test identities.
- The UI identifies this as preview authentication.
- Test numbers/codes remain private and are rotated.
- Keep the provider-neutral `(issuer, subject) -> UserId` boundary.

Firebase states that verification SMS requires its pay-as-you-go plan, while configured test numbers do not send an SMS. See [Firebase authentication limits](https://firebase.google.com/docs/auth/limits) and [Google's test phone-number guidance](https://cloud.google.com/identity-platform/docs/test-phone-numbers).

**Production gate:** Real Indian OTP provider selection, carrier testing, DLT responsibilities, abuse protection, and pricing remain mandatory before public registration.

Content from linked sources is rephrased for compliance with licensing restrictions.

### D8. Staff authentication — Decided

**Decision:** Use option A. Privileged access requires a separate stronger policy than resident/test OTP, with TOTP/passkey or an equivalent maintained approach and recent authentication for high-impact actions.

For the earliest preview, the admin console may remain local or restricted to named staff until this is complete.

### D9. Village directory source — Decided for preview

**Decision:** Use a constrained version of option C. Manually seed the 1–3 preview villages and their hierarchy, but require authoritative official codes, source attribution, source version/date, and alternate/local names. Do not import a national dataset.

**Revisit:** Validate an official bulk source and update process before geographic expansion.

### D10. Hosting and recovery — Decided

**Decision:** Add option E and use the zero-cost preview topology:

- Render Free Web Service for one .NET API container;
- static-exported Next.js admin served from the same API origin;
- Neon Free PostgreSQL;
- Neon Object Storage beta when available, otherwise text-only preview;
- Firebase test phone numbers;
- Expo EAS Free builds and Expo Push;
- provider subdomains only;
- manual encrypted local database exports and best-effort recovery.

No availability SLO, guaranteed RPO, or guaranteed RTO applies. Full limits and stop conditions are in `infrastructure-and-costs.md`.

### D11. Mobile distribution — Decided for preview

**Decision:** Android direct-distribution preview builds only. Keep iOS buildable and use local simulator testing, but do not distribute through either app store.

Google documents a [US$25 Play Console registration fee](https://support.google.com/googleplay/android-developer/answer/6112435). Apple distribution requires paid membership unless an eligible organization receives a [fee waiver](https://developer.apple.com/help/account/membership/fee-waivers). Both conflict with the current ₹0 constraint.

### D12. Legal age and child access — Decided for preview

**Decision:** Invite adults aged 18 or older only. Do not collect child data or claim a child-safe public service during the preview.

**Production gate:** Obtain legal/product review before allowing minors or broad self-service registration.

### D13. Initial reaction model — Decided

**Decision:** Use option A: one positive acknowledgement, with the final Telugu/English label selected during content design.

### D14. Announcement languages — Decided

**Decision:** Use option A. Publishers may provide Telugu, English, or both. Important preview notices should include both when a human reviewer is available. Never machine-translate authoritative notices without review.

### D15. User-generated content translation — Decided

**Decision:** Use option A. No automatic translation in the preview/MVP. Preserve and display the author-selected language tag.

### D19. Notification defaults — Decided for preview

**Decision:** Use option A. In-app notifications are enabled. Ask for push permission only after explaining its value. Ordinary activity push is off by default; Important announcement push is opt-in and best effort. Critical push does not exist in the preview.

Scheduled event reminders are deferred because free compute sleeps and cannot guarantee execution time.

### D21. Organization verification — Partially decided

**Preview decision:** Do not display real verification badges. Seeded/demo organizations must be visibly labeled `Demo` or `Preview`, never `Verified`.

**Still required for public launch:** evidence types, reviewers, validity, village scope, renewal, revocation, and appeal.

### D23. Branding boundary — Decided

**Decision:** Use option A. Runtime configuration covers display name, logo/theme, support, and legal links. Package IDs, signing, deep links, push identity, icons, and store metadata are build-time profiles.

## Additional conservative preview decisions

### D16. Profile visibility — Decided for preview

**Decision:** Public fields are display name and optional photo. A broad village relationship is public only through explicit opt-in. Phone/test identity, exact address/location, membership list, RSVP identity, reports, blocks, and staff notes remain private.

### D17. Account deletion and public contributions — Decided for preview

**Decision:** Use option A. Remove private profile and author identity, keep a `Deleted user` tombstone only where thread continuity needs it, and remove standalone posts unless a documented safety/legal hold applies.

This is a preview default and requires legal validation before public launch.

### D18. Preview retention — Decided for preview

**Decision:**

- security/admin audit: up to 90 days where storage permits;
- moderation reports/cases: 90 days after closure;
- processed outbox: 7 days;
- failed quarantine and unattached uploads: 24 hours;
- notifications: 30 days;
- manual local backups: latest two encrypted copies, then delete older copies;
- verification evidence: not collected.

Delete earlier when no longer needed. Longer production retention requires policy and budget review.

### D20. Directory public contact policy — Decided for preview

**Decision:** Publish institutional/public-office numbers only when an authoritative public source and review date are recorded. Do not publish personal office-holder numbers, exact residential addresses, or unverified emergency numbers.

A named directory owner under D22 must review every entry.

## Owner assignments

### D22. Moderator and content operations — Decided

**Decision:** The product owner will serve as preview moderator, content owner, support contact, directory owner, and Telugu reviewer. No after-hours or response-time SLA is promised at ₹0. The support channel can be configured before tester onboarding.

### D24. Free-provider account ownership — Decided

**Decision:** The product owner will own and retain recovery access to the GitHub, Render, Neon, Firebase, and Expo accounts. Production account ownership and organizational transfer can be revisited before a funded public launch.

## Reference contradictions and resolutions

| Source tension | Resolution |
|---|---|
| Reference home shows commerce tiles, product/property search, Orders, Sell/List, and Messages while Phase 1 is community-only | Remove those modules/tabs. Use Home, Community, Create, Notifications, More. |
| The image places a large hero and commerce grid before community information | Put Important announcements and upcoming events in the first daily-home viewport. Use the illustration in onboarding/empty states or compact supporting art. |
| Specification includes polls, lost & found, and opportunities, but the Phase 1 brief does not | Include general discussion posts only. Defer those content types. |
| Shared create includes listings | Preview Create contains Post for approved contributors and Event/Announcement only for assigned roles. |
| Reference includes Inbox/messaging and organizer questions | Exclude messaging. Use a deliberately public organization contact only where safe. |
| Verified notices are requested without a verification process | Show no real badge in preview. Implement the verification process before public claims. |
| Mobile OTP conflicts with ₹0 SMS | Use provider test numbers only and explicitly defer real registration. |
| Event reminders require an always-on scheduler | Defer scheduled reminders; keep the target outbox design. |
| Important alerts could be mistaken for emergency delivery | Exclude Critical alerts and state that preview notices are not an emergency channel. |
| Free hosting conflicts with production reliability targets | Label deployment as preview-only, accept cold starts/suspension/data-loss risk, and publish no SLA. |
| App-store distribution conflicts with ₹0 | Direct-distribute Android preview builds; iOS simulator only. |
| Recently viewed cache/offline drafts could imply full sync | Keep bounded read cache and local drafts only. |
| Telugu/English launch should not hardcode one region | Use extensible ICU localization and configurable local place terminology. |

## Non-blocking implementation questions

Resolve per slice without changing the accepted constraints:

- exact approved-contributor list and maximum testers;
- maximum post/comment text and draft quota;
- final positive-reaction label;
- flat comments versus one reply level, with flat recommended;
- post categories and Telugu labels;
- event capacity, with no waitlist recommended;
- exact media limits within the preview ceilings;
- support contact shown before messaging exists;
- whether any analytics beyond redacted operational logs is necessary, with none recommended initially.