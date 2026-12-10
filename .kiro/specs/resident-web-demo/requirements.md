# Resident web demo requirements

**Status:** Approved by the product owner for implementation (Phase 1A completion)  
**Parent spec:** #[[file:../villora-foundation/requirements.md]]  
**Related:** #[[file:../platform-foundation/requirements.md]]

## Purpose

Make Villora demonstrable in a browser and, after that, on an Android phone, using the real resident app
(`apps/mobile`). The demo shows the intended experience with fictional data. It is a demonstration, not the
product: it does not satisfy the parent requirements R3 to R16 and must never be described as doing so.

## Out of scope

- Real authentication, server-side content, publishing, moderation, push, reminders, Critical alerts,
  verification badges. These stay deferred under ADR 0007 and the parent spec.
- Hosting or deploying anything. Phase 1B work.
- A separate resident website. `apps/admin` stays an operations console.

## Requirements

### D1. Honest labelling
1. Every signed-in screen shall show a permanent notice that the data is fictional and nothing is published
   or sent. The welcome screen shall show a Demo label and say the experience is not connected to a real service.
2. Sample organizations shall carry a `(Demo)` suffix and a Demo label. No Verified badge shall appear.
3. Simulated interactions (reactions, event responses, drafts) shall say where they are stored.
4. Capabilities that are deferred (reminders, push) shall be shown as unavailable, not simulated as working.

### D2. Onboarding
1. The first screen shall show Villora branding, a language choice (English, Telugu) and a start action.
2. There shall be no sign-in and no phone number. The village choice shall be a display preference and say so.
3. Returning users shall land on Home; first-time users and users with invalid stored state shall land on Welcome.

### D3. Village experience
1. Home shall order content: important notices, upcoming events, local information, community preview.
2. A feed shall combine posts, notices and events, important notices first, then newest first, with a type filter.
3. Announcements shall show title, category, issuer, date, priority and detail, with category and
   "important only" filters, validity, and correction history where one exists.
4. Events shall show name, date and time in India time, venue, organizer, description and accessibility notes,
   with Going / Interested responses that change counts and persist across reloads.
5. Village information shall show panchayat, health, school, transport and public-service entries with source
   and last-reviewed date, and no phone numbers.
6. A profile shall show a sample user, the selected village and sample village relationships, and privacy notes.
7. The user shall be able to switch between two sample villages and see different content.
8. Create shall save drafts on the device only and shall state it cannot publish.

### D4. Languages
1. The interface shall be fully available in English and Telugu from resource files, switchable at any time.
2. A test shall fail on missing keys, mismatched placeholders, or Telugu strings without Telugu script.
3. User-authored content shall display in the language it was written in and shall not be translated. When a
   notice lacks the reader's language, it shall show the other language and say so.

### D5. Responsive and accessible
1. On narrow screens the app shall use bottom tabs (Home, Community, Create, Notifications, More); on wide
   screens a left sidebar and two-column layouts.
2. Controls shall have accessible names and roles, a 44 point minimum target, and a visible keyboard focus
   ring. Text and background colour pairs shall meet 4.5:1 and focus indicators 3:1.
3. Inactive screens shall not be reachable by keyboard or screen reader.

### D6. Data and server boundary
1. Sample data shall be separate from presentation, behind a `ContentSource`, and fictional, with no real
   people, phone numbers, emails or links.
2. Persisted local state shall be validated on load; unexpected data shall be discarded.
3. The app shall work with no API. Where an API address exists it shall call only endpoints that exist and
   shall report their status without affecting any screen.
4. The API shall permit browser calls only from explicitly configured origins; no wildcard.

### D7. Delivery
1. `pnpm demo` shall launch the app in a browser; `pnpm demo:build` shall produce a deployable static build.
2. The Android release configuration shall request only the INTERNET permission and use the approved identifier.
3. No APK shall be described as existing until it has been built and installed.
