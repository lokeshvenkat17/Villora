# Zero-cost deployment profile and future infrastructure

**Status:** Zero-cost preview decision accepted  
**Decision date:** 31 October 2026  
**Operating budget:** ₹0 / $0. No recurring fees, one-time store fees, metered overages, or paid SMS are authorized.

## What ₹0 can support

The free deployment is a **closed technical/community preview**, not a production service and not an emergency channel. It is intended to validate the product, UI, village model, authorization, accessibility, weak-network behavior, and a small amount of real usage.

Proposed ceiling:

- 1–3 manually curated villages;
- named adult testers only, within the authentication provider's test-account limit;
- text-first content with tightly bounded compressed images;
- Android direct-distribution preview builds;
- no app-store publication;
- no delivery or uptime commitment;
- no real SMS OTP, critical alerts, or dependable scheduled reminders;
- no automatic paid upgrade when any quota is reached.

A public community launch cannot honestly promise reliable OTP, notifications, recovery, moderation, and availability for ₹0.

## Accepted preview topology

```mermaid
flowchart LR
    APK[Expo Android preview build] --> API[Render Free .NET API]
    ADMIN[Static Next.js admin bundled with API] --> API
    API --> PG[(Neon Free PostgreSQL)]
    API --> OBJ[(Neon Object Storage beta)]
    API --> AUTH[Firebase test phone numbers]
    API --> PUSH[Expo Push, best effort]
    WORKER[Hosted worker while API is awake] --> PG
    WORKER --> OBJ
    WORKER --> PUSH
```

### API and admin: Render Free Web Service

- Deploy one container containing the ASP.NET Core API and the static-exported Next.js admin assets.
- Serve admin and API from the same Render origin. This avoids a second runtime and reduces browser session/CORS complexity.
- Do not add a payment method. Render states that when free outbound/build limits are exhausted without a payment method, services/builds are suspended rather than billed.
- Accept cold starts. [Render's free-service documentation](https://render.com/docs/free) says free web services spin down after 15 minutes without traffic and may take about one minute to start.
- The filesystem is ephemeral. Store no database, uploads, keys, or durable jobs on local disk.
- Use only one free web service. Render grants 750 free instance-hours per workspace per month, and free services can be suspended when limits are reached.
- Render explicitly says free instances should not be used for production applications. This topology is therefore preview-only.

### Database and media: Neon Free

Use one Neon Free project:

- PostgreSQL through Npgsql/EF Core;
- 1 GB maximum database storage;
- 100 CU-hours/month;
- 5 GB/month public network transfer;
- compute scales to zero after inactivity;
- one manual snapshot and six-hour restore history under the current free plan;
- no automatic overage billing on the Free plan. Neon says writes stop or compute is suspended when hard limits are reached.

These limits come from [Neon's Free plan documentation](https://neon.com/faqs/free-plan-limits-and-quotas).

Use [Neon Object Storage](https://neon.com/docs/storage/overview) only if its beta is enabled for the selected project/region. It exposes an S3-style API and currently includes 5 GB/project as part of the Neon backend preview. Select Singapore when supported because it is the closest currently documented storage region to the Indian preview audience. Render also lists [Singapore as an available service region](https://render.com/docs/regions), so place API, database, and storage there where free-plan availability permits.

Singapore is outside India. Before using real personal/community data, disclose and review cross-border processing and each provider's terms, retention, and subprocessors. Until that review, use synthetic or deliberately minimal named-tester data only.

Object Storage is beta. If it is unavailable or its free terms change, deploy the preview as text-only until another provider offers a hard-capped S3-compatible free plan. Do not silently switch to metered Cloudflare R2 or another card-backed service.

### Authentication: Firebase test phone numbers only

- Use Firebase Authentication's configured fictional/test phone numbers for the deployed preview.
- No SMS is sent; testers enter the configured test code.
- Keep test numbers/codes private, rotate them, and allowlist preview accounts.
- The UI must display **Preview authentication** and must not imply that a real phone was verified.
- Do not enable the Blaze/pay-as-you-go plan. Firebase's [authentication limits](https://firebase.google.com/docs/auth/limits) state that verification-code SMS is available only on the Blaze plan.
- Google's [test phone-number guidance](https://cloud.google.com/identity-platform/docs/test-phone-numbers) confirms that configured test numbers do not send SMS.

This validates the OTP screen and identity-token integration but does not validate Indian carrier delivery, DLT registration, abuse cost, or real phone ownership. Real mobile OTP remains a production gate.

### Mobile build and distribution: Expo Free

- Use EAS Free low-priority Android builds or local Android builds.
- Free EAS accounts cannot incur build/update overage charges; work waits for the next quota window when limits are exhausted, according to [Expo's plan documentation](https://docs.expo.dev/billing/plans).
- Expo Push currently has no send fee, but delivery is best effort. Use it only for preview validation.
- Distribute APKs directly to named testers. Do not publish to Google Play because [Google requires a US$25 registration fee](https://support.google.com/googleplay/android-developer/answer/6112435).
- Keep iOS buildable, but test with simulator/local tooling only. Device/App Store distribution requires Apple Developer membership unless an eligible organization receives a [fee waiver](https://developer.apple.com/help/account/membership/fee-waivers).

### Source control and CI: GitHub Free

- Keep CI within the repository plan's included usage.
- Use path filters, cancellation of superseded runs, short artifact retention, and no scheduled keep-alive jobs.
- Do not ping Render to prevent sleeping. Sleeping is part of the accepted zero-cost behavior.
- If the private-repository included allowance is exhausted, builds wait until the allowance resets. Do not enable paid overages.

Content from linked sources is rephrased for compliance with licensing restrictions.

## Zero-cost architecture adjustments

### Background work

The .NET hosted worker runs only while the Render API process is awake. It can process image jobs and immediate notification outbox items after user/API activity, but it cannot guarantee a future wake-up.

Therefore:

- keep the transactional outbox design;
- process due items opportunistically while awake;
- show in-app notifications when users next load data;
- treat preview push as best effort;
- defer scheduled event reminders;
- exclude critical alerts;
- do not add a free external ping/cron workaround that wastes quotas or creates another dependency.

This preserves the production design without pretending free compute is always on.

### Media quotas

Apply limits below provider ceilings so the service fails safely:

- maximum 2 images per post;
- client-compressed image target at or below 500 KB;
- maximum 1600 px longest edge unless accessibility/product evidence requires more;
- total accepted media soft cap 3.5 GB;
- disable new upload grants at the soft cap while preserving reads;
- failed quarantine objects removed within 24 hours;
- unattached processed objects removed within 24 hours;
- no video, SVG, document, or original full-resolution retention.

Exact values remain configurable within server-enforced maximums.

### Database quotas

- Alert in the dashboard/manual checklist at 60%, 75%, and 85% of 1 GB.
- Disable nonessential writes before the hard storage limit.
- Keep audit/outbox retention short for the preview, subject to safety needs.
- Avoid importing a national geography dataset; seed only selected villages and required hierarchy with official IDs.
- Avoid high-cardinality telemetry tables and store logs outside PostgreSQL only when the free platform already provides them.

### Backup and recovery

Free services do not provide the previously proposed production recovery posture.

Preview approach:

- use Neon's available manual snapshot before risky migrations;
- create a manual encrypted local `pg_dump` after meaningful test sessions and before schema changes;
- keep backup files outside the repository and never commit personal data;
- document a best-effort restore procedure;
- accept that recent preview data may be lost.

There is no preview availability SLO, guaranteed RPO, or guaranteed RTO. Do not onboard people who would suffer material harm from data loss or outage.

## Hard no-charge controls

1. Do not attach a payment method unless the user separately approves spending.
2. Select only plans that stop/suspend/fail at their free limit instead of billing overages.
3. Disable optional metered features and automatic plan upgrades.
4. Use provider-hosted subdomains; do not purchase a custom domain.
5. Configure application soft quotas below provider hard limits.
6. Check usage before each preview expansion.
7. Export data before a free-plan or beta term change.
8. Stop accepting new users/uploads when a ceiling is reached.
9. Treat promotional credits and trials as temporary, not as the operating model.
10. Any proposed service replacement must show its hard free cap, data retention, and no-charge behavior before use.

## Monthly cost

| Item | Preview choice | Authorized cost |
|---|---|---:|
| API + static admin | Render Free Web Service | $0 |
| PostgreSQL | Neon Free | $0 |
| Object storage | Neon Object Storage beta, within included limit | $0 |
| Authentication | Firebase configured test numbers, no SMS | $0 |
| Push | Expo Push, best effort | $0 |
| Builds/updates | Expo EAS Free within quota | $0 |
| CI | GitHub included usage | $0 |
| Domain | Provider subdomains | $0 |
| App stores | Not used | $0 |
| **Total authorized spend** | | **$0 / ₹0** |

Labor, internet, test devices, and the developer's existing computer are not cloud operating charges but still represent real project resources.

## Capabilities deferred by the ₹0 constraint

- real SMS OTP and carrier/DLT validation;
- Google Play and Apple App Store distribution;
- public self-service registration;
- always-on background processing;
- dependable event reminders;
- critical/emergency alerts;
- uptime, latency, backup, RPO, or RTO commitments;
- database high availability and managed daily backups;
- broad village/member scale;
- large media libraries;
- paid monitoring, support, security review, translation, or legal services.

## Exit criteria from free preview

Do not upgrade automatically. Ask for an explicit budget decision when any condition occurs:

- real residents need real phone OTP;
- app-store distribution is required;
- more testers are needed than safe test-number capacity;
- database exceeds 750 MB or media exceeds 3.5 GB;
- monthly public database transfer approaches 4 GB;
- cold start causes unacceptable abandonment;
- scheduled reminders or timely moderation notifications become necessary;
- users rely on notices for safety or essential services;
- data-loss tolerance becomes lower than best effort;
- a provider changes or removes a free/beta plan.

At that point, replace the preview profile with a funded pilot design. The previously evaluated DigitalOcean, AWS, and Azure options remain valid future candidates, but none is authorized now.