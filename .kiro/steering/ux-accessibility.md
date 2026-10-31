---
inclusion: fileMatch
fileMatchPattern: 'apps/**/*.{ts,tsx}'
---

# Villora UX and accessibility guardrails

- Preserve the reference identity as configurable defaults: primary `#176B45`, deep green `#123A2B`, accent `#EB892F`, information `#2878AB`, background `#F7FBF4`, surface `#FFFFFF`, border `#D9E4DD`.
- Community information takes visual priority. Do not put a large marketing illustration or future commerce grid before urgent notices and upcoming events on the daily home screen.
- Show selected village clearly on village-scoped primary screens and before consequential create/publish actions.
- Mobile primary navigation is Home, Community, Create, Notifications, More for MVP. Hide unauthorized create choices rather than showing dead actions, while relying on API authorization.
- Use familiar local terms and short plain-language Telugu/English. Do not mix scripts without purpose or imply an automatic translation.
- Body text should generally be at least 16 px-equivalent. Support dynamic type and long translated labels without clipping or hiding actions.
- Interactive targets are at least 44×44 points, have accessible names/roles/states, visible focus where applicable, and do not rely on icon/color alone.
- Meet WCAG 2.2 AA contrast. Validate semantic status colors in every theme; do not place text directly over detailed artwork.
- Preserve logical screen-reader and keyboard order. Move focus deliberately after navigation, dialogs, sheets, validation failure, and asynchronous completion.
- Announce OTP timer/resend, loading, queued draft, upload, error, and success status without noisy repeated announcements.
- Every data screen needs intentional loading, empty, stale/offline, error, retry, and permission-denied treatment.
- Low-data mode uses text and thumbnails first, no autoplay, no automatic full-image prefetch, and an explicit full-media action.
- A pending or uncertain write is visibly pending. Never show success before server confirmation; preserve user input after recoverable errors.
- Show source, verification state, last-verified date, correction history, expiry, and priority in plain text where relevant.
- Notifications should explain value before requesting OS permission. Do not use promotional categories or coercive prompts.
- Manually test critical mobile journeys with TalkBack and VoiceOver, admin journeys by keyboard/screen reader, and Telugu rendering on representative devices.