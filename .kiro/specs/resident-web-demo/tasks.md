# Resident web demo tasks

`[x]` built and verified here. `[~]` prepared, not run here. `[ ]` not done.

## Browser demo

- [x] 1. Web support for the existing app (react-native-web, react-dom, metro runtime), static export, SPA fallback, local server. (D7)
- [x] 2. Design tokens, breakpoints, accessible primitives with visible focus and 44 pt targets. (D5)
- [x] 3. English and Telugu resources, typed keys, parity tests, language switcher. (D4)
- [x] 4. Fictional two-village data layer behind `ContentSource`, with date resolution and tests. (D3, D6)
- [x] 5. Local demo state with persistence, validation and tests. (D6)
- [x] 6. Welcome and village selection. (D2)
- [x] 7. Home, Community feed with filter, Announcements (filters, detail, corrections), Events (detail, RSVP), Village information, Notifications, Create drafts, More, Profile, About. (D3)
- [x] 8. Responsive layout: bottom tabs and sidebar. (D5)
- [x] 9. Optional API status via generated client; CORS allowlist and tests. (D6)
- [x] 10. 87 Jest tests; 27-check headless Chrome walkthrough at desktop and phone sizes; contrast tests. (D1 to D6)
- [~] 11. Manual TalkBack, VoiceOver and keyboard review, and Telugu human review. Owner action. (D4, D5)

## Android

- [x] 12. Identifier, icons, splash, reduced permissions, EAS profiles, verified through `expo prebuild`. (D7)
- [~] 13. `assembleRelease`, install and launch on a phone or emulator, recorded in `docs/operations/android-apk.md`. Needs JDK 17 and Android SDK. (D7)
- [ ] 14. A hosted copy of the web build. Out of scope; needs an approved free host.

## Next

Phase 1B (`villora-identity`): see `platform-foundation/tasks.md`. The demo's `ContentSource` is the seam where the
first server-backed content replaces sample data.
