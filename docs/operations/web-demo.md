# Villora web demo

A runnable demonstration of the resident experience, in a browser or on an Android phone. It is built from
the real resident app (`apps/mobile`, Expo + React Native Web). It is **not** a separate website, and it is
**not** the admin console (`apps/admin`).

**Everything in the demo is fictional and simulated.** Two sample villages, their people, organizations,
notices, events and posts are made up. No server is required and nothing is published or sent.

## Run it

```sh
pnpm install --frozen-lockfile
pnpm demo                 # http://localhost:8081
```

Requirements: Node 24 and pnpm 12 only. No account, no cloud service, no cost.

Static build (what you would host later):

```sh
pnpm demo:build           # apps/mobile/dist
pnpm demo:serve           # http://localhost:8081
```

## What to show

1. **Welcome.** Villora branding, a visible Demo label, language choice (English or Telugu), "Start the demo".
   There is no sign-in and no phone number.
2. **Choose a village.** Two fictional villages. The choice only changes what you see.
3. **Home.** Important notices first, then upcoming events, local information tiles, and a community preview.
4. **Community.** One feed with filters (All, Discussions, Notices, Events). Tap *Helpful* on a post.
5. **Announcements.** Filter by category or "Important only". Open the water-supply notice to see priority,
   issuer, validity and a correction history. One notice is English-only and shows a language note in Telugu.
6. **Events.** Open *Gram Sabha meeting*; choose *I'm going* or *Interested* and watch the counts change.
7. **Village information.** Panchayat, health, school, transport and public services, each with source and
   last-reviewed date.
8. **Language.** More, then Language. The whole interface switches to Telugu. User posts stay in the language
   they were written in and are never translated.
9. **Profile.** Demo user, selected village, sample village relationships, privacy notes.
10. **Create.** Saves a draft on the device only. It cannot publish, and says so.
11. **Resize the window.** Wide: left sidebar and two columns. Narrow: bottom tabs.

## What is real and what is simulated

| Area | Status |
|---|---|
| Screens, navigation, responsive layout, language switching, Telugu rendering | Real |
| Reactions, event responses, notification read state, drafts | **Simulated.** Stored on this device only (browser local storage / app storage). Nothing is sent to a server. |
| Villages, announcements, events, posts, directory | **Simulated.** Fictional sample data in `apps/mobile/src/data/demo`. |
| Sign-in | **Simulated.** There is none. A real flow would use preview authentication with test numbers (not built). |
| Notifications | **Simulated.** An inbox generated from the sample content. No push. |
| Event reminders, Critical alerts, verification badges | **Not implemented**, on purpose (deferred in the ₹0 preview). The event page says reminders are unavailable. |
| API connection | **Real, but minimal.** The only server endpoints that exist are `GET /api/v1/health/live` and `/ready`. In development the About screen calls them with the generated TypeScript client. |

The data layer is separated from the screens. Screens read from a `ContentSource`
(`src/data/source.ts`); today the only implementation is the demo source. A server-backed source replaces
it in the first slice that has real endpoints.

## Behaviour without the API

The demo does not need the API. A static build has no server address and says so on the About screen. In
development it probes `http://localhost:5080` and shows "Server reachable" or "Server not reachable". Both
cases leave every screen working. To point a build at another API, set `EXPO_PUBLIC_API_BASE_URL` when
building. It is public and compiled into the bundle, so never put a secret there.

The API allows browser calls only from origins listed in `Cors:AllowedOrigins`. The development settings
list `http://localhost:8081`; the default is none.

## Languages

English and Telugu, from `apps/mobile/src/i18n/locales/{en,te}.json`. A test fails if the two files differ
in keys or placeholders, or if a Telugu string contains no Telugu script. Dates and times use the
`Intl` formatter for `en-IN` / `te-IN` in India time.

**The Telugu text has not been reviewed by a fluent speaker.** Review it before showing it to Telugu
speakers as a polished product.

## Hosting the static build for free (not done)

Nothing is deployed. `dist/` is plain static files (single-page app with a `404.html` fallback), so any static
host works. Free candidates include Cloudflare Pages, Netlify and GitHub Pages. **Check current terms and
limits yourself first.** For example, GitHub Pages on a free plan has historically required a public
repository. ADR 0007 applies: attach no payment method, enable no paid plan, and stop if a limit is reached.
A host that serves the app under a sub-path (such as `https://owner.github.io/Villora/`) needs
`experiments.baseUrl` set in `app.config.ts` before building. The build contains only fictional data and no
secrets.

## Limits

- Demo only: no real users, no real data, no availability promise.
- Browser storage is per browser profile; clearing site data resets the demo (More, then "Reset demo data" does it too).
- Telugu text relies on the device or browser having a Telugu font, which current macOS, Android and Windows do.
- Hidden tab screens stay mounted and are marked `inert`, so they are skipped by keyboard and screen readers.
  Manual TalkBack, VoiceOver and keyboard review has **not** been done; only automated checks and a scripted
  browser run.
