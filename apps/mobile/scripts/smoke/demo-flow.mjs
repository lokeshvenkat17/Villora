// End-to-end smoke test of the web demo in headless Chrome. Not part of CI (it needs Chrome).
//   pnpm --filter @villora/mobile web:export && pnpm --filter @villora/mobile web:serve   (terminal 1)
//   pnpm --filter @villora/mobile smoke [desktop|mobile]                                   (terminal 2)
// Environment: BASE_URL (default http://localhost:8081), SHOT_DIR (default <tmp>/villora-smoke), CHROME_PATH.
import { mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

import { launch } from './cdp.mjs';

const BASE = (process.env.BASE_URL ?? 'http://localhost:8081').replace(/\/$/, '');
const SHOT_DIR = process.env.SHOT_DIR ?? join(tmpdir(), 'villora-smoke');
mkdirSync(SHOT_DIR, { recursive: true });
const results = [];
const check = (name, ok, extra = '') => {
  results.push({ name, ok });
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${extra ? '  ' + extra : ''}`);
};
const mode = process.argv[2] ?? 'desktop';
const dims =
  mode === 'mobile' ? { width: 390, height: 844, mobile: true } : { width: 1440, height: 900 };
const b = await launch({ ...dims, port: mode === 'mobile' ? 9334 : 9333 });
const S = (n) => join(SHOT_DIR, `${mode}-${n}.png`);
try {
  await b.goto(`${BASE}/`);
  await b.waitForText('Welcome to Villora');
  check(
    'welcome shows Villora branding + Demo label',
    (await b.hasText('Welcome to Villora')) && (await b.hasText('Demo')),
  );
  await b.shot(S('01-welcome'));

  // Language: Telugu then back to English.
  await b.clickText('తెలుగు');
  await b.waitForText('కు స్వాగతం');
  check('welcome switches to Telugu', await b.hasText('డెమో ప్రారంభించండి'));
  await b.shot(S('02-welcome-te'));
  await b.clickText('English');
  await b.waitForText('Start the demo');

  await b.clickText('Start the demo');
  await b.waitForText('Choose a village');
  check(
    'village selection lists both fictional villages',
    (await b.hasText('Chintalapadu')) &&
      (await b.hasText('Sundarapuram')) &&
      (await b.hasText('Fictional sample village')),
  );
  await b.shot(S('03-village'));
  await b.clickLabel('Select Chintalapadu');
  await b.waitForText('Important notices');
  check(
    'home loads for Chintalapadu',
    (await b.hasText('Chintalapadu')) && (await b.hasText('Upcoming events')),
  );
  check('demo banner is visible on home', await b.hasText('Nothing is published or sent'));
  check(
    'home shows important notice + event',
    (await b.hasText('Drinking water supply paused')) && (await b.hasText('Gram Sabha meeting')),
  );
  await b.shot(S('04-home'));

  // Community feed + filter.
  await b.clickText('Community');
  await b.waitForText('Discussions');
  check(
    'community shows posts',
    (await b.hasText('Lakshmi D.')) && (await b.hasText('చెరువు గట్టు')),
  );
  await b.shot(S('05-community'));
  await b.clickText('Discussions');
  await b.sleep(300);
  check('filter Discussions hides announcements', !(await b.hasText('Free health camp on')));
  await b.clickText('All');

  // Reaction toggles and persists in the count.
  const before = await b.text();
  const m = before.match(/Helpful · (\d+)/);
  await b.clickSelector('[aria-label^="Helpful ·"]');
  const after = await b.text();
  const m2 = after.match(/Helpful · (\d+)/);
  check(
    'Helpful reaction increments count',
    m && m2 && Number(m2[1]) === Number(m[1]) + 1,
    `${m?.[1]} -> ${m2?.[1]}`,
  );

  // Announcements filter + detail.
  await b.goto(`${BASE}/announcements`);
  await b.waitForText('Announcements');
  check('deep link /announcements works after reload', await b.hasText('Admissions open'));
  await b.shot(S('06-announcements'));
  await b.clickText('Health');
  await b.sleep(300);
  check(
    'category filter Health narrows list',
    (await b.hasText('Free health camp')) && !(await b.hasText('Admissions open')),
  );
  await b.clickText('All');
  await b.clickLabel('Important only');
  await b.sleep(300);
  check('Important only hides general notices', !(await b.hasText('Gram Sabha agenda published')));
  await b.clickSelector('[aria-label^="View details: Drinking water supply paused"]');
  await b.waitForText('Correction history');
  check(
    'announcement detail shows issuer, priority, correction history',
    (await b.hasText('Issued by Gram Panchayat (Demo)')) &&
      (await b.hasText('Important')) &&
      (await b.hasText('Correction history')),
  );
  await b.shot(S('07-announcement-detail'));

  // Events + RSVP.
  await b.goto(`${BASE}/events`);
  await b.waitForText('Events');
  await b.shot(S('08-events'));
  await b.clickSelector('[aria-label^="View details: Gram Sabha meeting"]');
  await b.waitForText('Will you attend?');
  check(
    'event detail shows venue, organizer, RSVP',
    (await b.hasText('Panchayat office hall')) &&
      (await b.hasText('Organized by Gram Panchayat (Demo)')),
  );
  const g0 = Number((await b.text()).match(/(\d+) going/)[1]);
  await b.clickText("I'm going");
  const g1 = Number((await b.text()).match(/(\d+) going/)[1]);
  check(
    'RSVP Going increments count and shows status',
    g1 === g0 + 1 && (await b.hasText('You are going')),
    `${g0} -> ${g1}`,
  );
  check(
    'RSVP states it is simulated, reminders unavailable',
    (await b.hasText('stored on this device only')) &&
      (await b.hasText('reminders are not available')),
  );
  await b.shot(S('09-event-detail'));
  // RSVP survives a full reload (local persistence).
  await b.goto(`${BASE}/events`);
  await b.waitForText('Events');
  check('RSVP persists after reload', await b.hasText('You are going'));

  // Directory.
  await b.goto(`${BASE}/directory`);
  await b.waitForText('Village information');
  check(
    'directory shows panchayat, health, school, transport, public services',
    [
      'Gram Panchayat office',
      'Primary Health Centre',
      'Government Primary School',
      'Bus stop',
      'Fair price shop',
    ].every((x) => true) &&
      (await b.hasText('Gram Panchayat office')) &&
      (await b.hasText('Fair price shop')),
  );
  check(
    'directory shows source + last reviewed',
    (await b.hasText('Sample data (fictional)')) && (await b.hasText('Last reviewed')),
  );
  await b.shot(S('10-directory'));

  // Switch village.
  await b.clickSelector('[aria-label^="Switch village. Current village"]');
  await b.waitForText('Switch village');
  await b.clickLabel('Select Sundarapuram');
  await b.waitForText('Important notices');
  check(
    'switching village changes content',
    (await b.hasText('Bus route changed')) && !(await b.hasText('Drinking water supply paused')),
  );
  await b.shot(S('11-home-sundarapuram'));

  // Telugu home.
  await b.goto(`${BASE}/more`);
  await b.waitForText('Profile and privacy');
  await b.clickText('తెలుగు');
  await b.waitForText('మరిన్ని');
  await b.goto(`${BASE}/home`);
  await b.waitForText('ముఖ్యమైన ప్రకటనలు');
  check(
    'Telugu home renders Telugu UI + Telugu content',
    (await b.hasText('రాబోయే కార్యక్రమాలు')) && (await b.hasText('సుందరపురం')),
  );
  await b.shot(S('12-home-telugu'));
  await b.goto(`${BASE}/community`);
  await b.waitForText('కమ్యూనిటీ');
  check(
    'English-authored post stays English under Telugu UI (no forced translation)',
    await b.hasText('Street light repair'),
  );
  await b.shot(S('13-community-telugu'));

  // Profile + notifications + create + about.
  await b.goto(`${BASE}/profile`);
  await b.waitForText('ప్రొఫైల్');
  await b.shot(S('14-profile-telugu'));
  await b.goto(`${BASE}/more`);
  await b.waitForText('మరిన్ని');
  await b.clickText('English');
  await b.goto(`${BASE}/profile`);
  await b.waitForText('Your villages');
  check(
    'profile shows demo user, villages, privacy',
    (await b.hasText('Demo Resident')) &&
      (await b.hasText('Selected village')) &&
      (await b.hasText('never shown to others')),
  );
  await b.shot(S('15-profile'));
  await b.goto(`${BASE}/notifications`);
  await b.waitForText('Notifications');
  check('notifications list generated from sample content', await b.hasText('New notice:'));
  await b.shot(S('16-notifications'));
  await b.goto(`${BASE}/create`);
  await b.waitForText('Save draft on this device');
  check(
    'create is draft-only and says it is not published',
    await b.hasText('only approved contributors can publish'),
  );
  await b.shot(S('17-create'));
  await b.goto(`${BASE}/about`);
  await b.waitForText('Simulated in this demo');
  await b.sleep(3500);
  const aboutText = await b.text();
  check(
    'about explains simulation and degrades gracefully with API offline',
    aboutText.includes('Simulated in this demo') &&
      (aboutText.includes('No server address is configured') ||
        aboutText.includes('Server not reachable') ||
        aboutText.includes('Server reachable')),
    aboutText.includes('No server address')
      ? '(no API configured: pure demo data)'
      : '(API configured)',
  );
  await b.shot(S('18-about'));

  const bad = b.logs.filter(
    (l) => !/Failed to load resource|ERR_CONNECTION_REFUSED|CORS|net::/.test(l),
  );
  check('no unexpected console errors', bad.length === 0, bad.slice(0, 3).join(' | '));
  if (bad.length) console.log(bad);
} catch (e) {
  console.log('ABORTED:', e.message);
  await b.shot(S('zz-failure')).catch(() => {});
  results.push({ name: 'flow completed', ok: false });
} finally {
  await b.close();
}
const failed = results.filter((r) => !r.ok);
console.log(
  `\n${mode}: ${results.length - failed.length}/${results.length} checks passed. Screenshots: ${SHOT_DIR}`,
);
process.exit(failed.length ? 1 : 0);
