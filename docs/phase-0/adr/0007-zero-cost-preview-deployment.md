# ADR 0007: Use a hard-capped zero-cost preview deployment

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner
- **Decision owner:** Product owner

## Context

The product owner is not willing to incur deployment, SMS, domain, app-store, or usage-overage cost at this stage. The original paid pilot recommendation therefore cannot be used. Free services do not provide production uptime, backups, always-on workers, real SMS, or store distribution.

## Decision

Deploy only a closed technical/community preview with an authorized cost of ₹0/$0:

- Render Free Web Service for one containerized .NET API, opportunistic worker, and same-origin static Next.js admin assets;
- Neon Free PostgreSQL and Neon S3-style Object Storage beta when available;
- Firebase configured fictional/test phone numbers with no SMS and no Blaze billing;
- Expo Free builds/updates and best-effort push;
- Android direct APK distribution to named adult testers;
- provider subdomains, no purchased domain or app stores;
- manual encrypted local database exports and best-effort recovery.

Do not attach payment methods or enable overage. Application soft quotas must stop writes/uploads before provider ceilings. If a provider requires a billable account, remove or disable that capability rather than substitute another metered service without approval.

The preview excludes public self-registration, real phone verification, Critical alerts, real organization verification badges, guaranteed scheduled reminders, public app-store release, and all availability/RPO/RTO commitments.

## Consequences

### Positive

- The application can be deployed and evaluated without authorized cash spend.
- The target .NET/PostgreSQL/S3/provider-boundary architecture remains testable.
- Hard limits prevent accidental bills.

### Negative

- Render may sleep after inactivity and cold start slowly; its free documentation says it is not for production.
- The worker cannot guarantee future scheduled execution.
- Neon free storage/transfer is small and Object Storage is beta.
- Test phone numbers do not prove control of a real phone or Indian delivery.
- Android installation and updates are manual; iOS device distribution is unavailable.
- Preview data can be lost and no uptime/recovery promise is possible.

## Source basis

- [Render Free limitations](https://render.com/docs/free)
- [Neon Free quotas and hard-stop behavior](https://neon.com/faqs/free-plan-limits-and-quotas)
- [Neon Object Storage](https://neon.com/docs/storage/overview)
- [Firebase authentication/SMS limits](https://firebase.google.com/docs/auth/limits)
- [Google configured test phone numbers](https://cloud.google.com/identity-platform/docs/test-phone-numbers)
- [Expo Free plan behavior](https://docs.expo.dev/billing/plans)
- [Google Play registration fee](https://support.google.com/googleplay/android-developer/answer/6112435)
- [Apple fee-waiver eligibility](https://developer.apple.com/help/account/membership/fee-waivers)

Content from linked sources is rephrased for compliance with licensing restrictions.

## Revisit when

Any real residents require SMS registration, an app-store release, more than the safe tester quota, dependable reminders, safety-relevant alerts, stronger recovery, an always-on service, or storage/transfer beyond the free ceilings. Revisit through an explicit funded-pilot ADR; never auto-upgrade.