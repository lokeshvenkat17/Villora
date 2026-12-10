# Resident web demo design

**Requirements:** #[[file:requirements.md]]

## Decisions

| Decision | Choice | Reason / revisit |
|---|---|---|
| One resident app | Expo Router app in `apps/mobile` runs on web, Android and iOS | One codebase, as approved. `apps/admin` is untouched. |
| Web output | `web.output: 'single'` (single-page build) plus a `404.html` copy | Static export of every route needs `generateStaticParams` for the `[id]` routes and server-safe rendering of storage and window APIs. A single-page build deploys on any static host. Revisit if SEO matters (it does not for a closed preview). |
| Navigation | Tabs hold both the five tabs and secondary routes (announcements, events, directory, profile, about), hidden from the bar with `tabBarButton: () => null` | Keeps the sidebar visible on desktop and gives clean URLs. `href: null` was rejected: on a cold load it replaced the URL with `/home`. |
| Router startup | The navigator is always mounted; a loading view overlays it until stored state and the icon font are ready | Unmounting it while loading made Expo Router drop the incoming URL. |
| Content source | `ContentSource` interface with `kind: 'demo'`, one implementation, provided by `ContentProvider` | Separates data from screens and gives a seam for the first server-backed slice. Not a repository framework. |
| Dates | Fixtures use day offsets from an injected clock; text may use `{date:+N}` tokens | The demo always looks current, and static sample text cannot contradict computed dates. |
| Local state | Pure reducer, AsyncStorage persistence, validated on load | Works on web (localStorage) and native. Corrupt or foreign data resets safely. |
| i18n | `i18next` + `react-i18next`, JSON resources, typed keys, own instance | ICU-style plural/select formatting is not used yet; sample strings avoid plurals (`{{n}}` interpolation). `i18next-icu` is deferred to task 1.10. |
| Fonts | System fonts, plus the Ionicons font for icons | No bundled Telugu font; line height is increased for Telugu. |
| API access | Generated `@villora/api-client`, TanStack Query, probe of `health/live` and `health/ready` only | Connects only what exists. Default address only in a web development session. |
| CORS | Config-driven allowlist, off by default, wildcard refused at startup, GET only | Needed for `localhost:8081` to call `localhost:5080`. Writes must extend it deliberately. |
| Package pins | `i18next` 27.2.3 and `@tanstack/react-query` 5.108.2, not the newest patch | The newest releases were under pnpm's one-day release-age policy, which is kept on. |
| Android permissions | `blockedPermissions` removes overlay, storage and vibrate | Least privilege; the app needs only INTERNET. |

## Structure

```text
apps/mobile
  app/                    routes: welcome, village, (tabs)/{home,community,create,notifications,more,...}
  src/components/         AppText, Touchable, Button, Chip, Badge, Card, cards, TopBar, RsvpPanel
  src/data/               types, ContentSource, ContentProvider, demo/{fixtures,resolve,index}
  src/state/              demoState (reducer, sanitize), storage, DemoStateProvider
  src/i18n/               locales/{en,te}.json, format, localized, useLang
  src/theme/              tokens, breakpoints
  src/api/                config, useApiStatus
  __tests__/              87 Jest tests
  scripts/smoke/          optional headless-Chrome end-to-end check
```

## Correctness properties

1. Selecting a village changes only which sample content is shown; no screen branches on it for permissions.
2. A reaction or RSVP changes the displayed count by exactly one and is reversible.
3. Stored state that fails validation is never partially trusted.
4. Telugu and English resources have identical keys and placeholders.
5. Content text is never altered or translated by the app.
6. Reloading any route URL shows that route, not Home.

## Security and privacy notes

- No secrets, tokens or personal data exist in the app or its data. `EXPO_PUBLIC_*` values are public.
- The demo stores language, village, reactions, responses and drafts in local storage only.
- CORS is least-privilege (explicit origins, GET, no credentials).
- Debug-keystore signing of the preview APK is documented as unsuitable for stores.

## Known gaps

No human Telugu review. No manual TalkBack, VoiceOver or keyboard-only review. Not run on a physical phone.
Native Android and iOS builds not run. `eslint` 9 is flagged deprecated by pnpm.
