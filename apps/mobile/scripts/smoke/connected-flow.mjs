// End-to-end check of the connected app in headless Chrome: real villages, sign-in, Daily Needs ordering, the
// seller portal and the delivery portal. Not part of CI (needs Chrome, PostgreSQL, the API and local personas).
//   pnpm demo                                    (API + web on http://localhost:8081)
//   CUSTOMER_PHONE=… SELLER_PHONE=… AGENT_PHONE=… SIGNIN_CODE=… node apps/mobile/scripts/smoke/connected-flow.mjs
// Phones and the code are local synthetic personas; pass them through the environment, never commit them.
import { mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { launch } from './cdp.mjs';

const BASE = (process.env.BASE_URL ?? 'http://localhost:8081').replace(/\/$/, '');
const CUSTOMER_PHONE = process.env.CUSTOMER_PHONE;
const SELLER_PHONE = process.env.SELLER_PHONE;
const AGENT_PHONE = process.env.AGENT_PHONE;
const SIGNIN_CODE = process.env.SIGNIN_CODE;
if (!CUSTOMER_PHONE || !SELLER_PHONE || !AGENT_PHONE || !SIGNIN_CODE) {
  console.error(
    'Set CUSTOMER_PHONE, SELLER_PHONE, AGENT_PHONE and SIGNIN_CODE to local synthetic personas.',
  );
  process.exit(2);
}
const SHOT_DIR = process.env.SHOT_DIR ?? join(tmpdir(), 'villora-smoke');
mkdirSync(SHOT_DIR, { recursive: true });
const mode = process.argv[2] ?? 'mobile';
const S = (n) => join(SHOT_DIR, `${mode}-connected-${n}.png`);

const results = [];
const check = (name, ok) => {
  results.push(ok);
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}`);
};

const dims =
  mode === 'mobile' ? { width: 400, height: 860, mobile: true } : { width: 1366, height: 900 };
const b = await launch({ ...dims, port: 9336 });
const typeInto = async (label, text) => {
  await b.clickLabel(label);
  await b.evaluate(`document.querySelector('[aria-label=${JSON.stringify(label)}]').select?.()`);
  await b.send('Input.insertText', { text });
  await b.sleep(200);
};
// Clicks the nth visible button whose accessible name is exactly `text`, with real mouse events.
// (Button text also contains the icon glyph, so the accessible name is the reliable match.)
const clickNth = async (text, n) => {
  let found = false;
  for (let attempt = 0; attempt < 30 && !found; attempt++) {
    found = await b.evaluate(
      `(() => { const els = [...document.querySelectorAll('[role=button]')].filter(e => e.checkVisibility() && e.getAttribute('aria-label') === ${JSON.stringify(text)}); const e = els[${n}]; if (!e) return false; e.setAttribute('data-nth', '1'); return true; })()`,
    );
    if (!found) await b.sleep(200);
  }
  if (!found) {
    const seen = await b.evaluate(
      `[...document.querySelectorAll('[role=button]')].filter(e => e.checkVisibility()).map(e => JSON.stringify(e.innerText.trim())).join(', ')`,
    );
    throw new Error(`No button #${n} with text ${text}. Visible buttons: ${seen}`);
  }
  await b.clickSelector('[data-nth="1"]');
  await b.evaluate(
    `document.querySelectorAll('[data-nth]').forEach(e => e.removeAttribute('data-nth'))`,
  );
};
const signIn = async (phone) => {
  await b.waitForText('Mobile number');
  await typeInto('Mobile number', phone);
  await b.clickText('Send code');
  await b.waitForText('Nothing was sent by SMS');
  await typeInto('Code', SIGNIN_CODE);
  await b.clickText('Sign in');
};
const signOut = async () => {
  await b.clickText('Sign out');
  await b.waitForText('Mobile number');
};

try {
  // Welcome: no Demo label or fictional villages; a Preview label instead.
  await b.goto(`${BASE}/`);
  await b.waitForText('Get started');
  check(
    'welcome has no Demo label',
    !(await b.hasText('Start the demo')) && !(await b.hasText('Fictional')),
  );
  check('welcome shows the preview scope', await b.hasText('Narayanavanam and Nagari'));
  await b.shot(S('01-welcome'));

  // Village: real mandals from LGD, then a real village.
  await b.clickText('Get started');
  await b.waitForText('Your mandal');
  await b.waitForText('Narayanavanam');
  check(
    'only the two pilot mandals are offered',
    (await b.hasText('Nagari')) && !(await b.hasText('Ananthagiri')),
  );
  await b.shot(S('02-mandals'));
  await b.clickLabel('Narayanavanam, Tirupati district');
  await b.waitForText('Villages in Narayanavanam');
  check(
    'Narayanavanam lists its LGD villages',
    (await b.hasText('Kasimmitta')) && (await b.hasText('Narayanavanam (Ct)')),
  );
  await b.clickLabel('Select Narayanavanam (Ct)');
  await b.waitForText('Quick actions');
  check(
    'home shows the village and colourful quick actions',
    (await b.hasText('Daily needs')) && (await b.hasText('Narayanavanam (Ct)')),
  );
  check(
    'home has no fictional content or demo banner',
    !(await b.hasText('Nothing is published or sent')) &&
      (await b.hasText('No announcements for this village yet')),
  );
  await b.shot(S('03-home'));

  // Daily Needs: shop, cart, sign-in on checkout, order.
  await b.clickText('Order now');
  await b.waitForText('Sri Venkateswara Kirana');
  await b.shot(S('04-shops'));
  await b.clickLabel('Sri Venkateswara Kirana');
  await b.waitForText('Sona Masoori rice');
  // Categories come in the server's order (dairy, fruits, groceries, …). "Add" buttons: Curd, Milk, Bananas, oil, rice…
  await clickNth('Add', 1); // Milk ×1 (₹30)
  await clickNth('Add', 3); // Milk is now a stepper, so index 3 is Sona Masoori rice ×1
  await b.clickLabel('Add one Sona Masoori rice'); // rice ×2 (₹130)
  check('cart shows items and the rupee total', await b.hasText('3 items · ₹160'));
  await b.shot(S('05-cart'));
  await b.clickText('Review order');
  await signIn(CUSTOMER_PHONE);
  await b.waitForText('Delivery address');
  await typeInto('Delivery address', 'House 12, Temple Street, near the bus stop');
  await typeInto('Contact phone', CUSTOMER_PHONE);
  await b.shot(S('06-checkout'));
  await b.clickText('Place order · ₹160');
  await b.waitForText('Order placed');
  check('order is placed and confirmed by the server', true);
  await b.clickText('View my orders');
  await b.waitForText('Placed');
  check('my orders shows the order with its total', await b.hasText('Total ₹160'));
  await b.shot(S('07-my-orders'));
  await b.goto(`${BASE}/sign-in`);
  await signOut();

  // Seller portal: separate entry, accept the order.
  await b.goto(`${BASE}/seller`);
  await signIn(SELLER_PHONE);
  await b.waitForText('Villora commission: 5%');
  check('seller portal opens for a registered seller', await b.hasText('Accept'));
  await b.shot(S('08-seller'));
  await b.clickText('Accept');
  await b.waitForText('Accepted by the shop');
  check('seller accepts the order', true);
  await signOut();

  // Delivery portal: claim, then deliver with UPI.
  await b.goto(`${BASE}/delivery`);
  await signIn(AGENT_PHONE);
  await b.waitForText('Take this delivery');
  check(
    'agent sees the order without the address before claiming',
    !(await b.hasText('House 12, Temple Street')),
  );
  await b.clickText('Take this delivery');
  await b.waitForText('Collect ₹160');
  check(
    'after claiming, the agent sees the address and amount',
    await b.hasText('House 12, Temple Street'),
  );
  await b.shot(S('09-delivery'));
  await b.clickText('Delivered · UPI received');
  await b.waitForText('Paid by UPI: ₹160');
  check('delivery records the UPI payment', true);
  await signOut();

  // Telugu.
  await b.goto(`${BASE}/more`);
  await b.waitForText('Language');
  await b.clickText('తెలుగు');
  await b.goto(`${BASE}/home`);
  await b.waitForText('త్వరిత చర్యలు');
  check('home works in Telugu', await b.hasText('రోజువారీ అవసరాలు'));
  await b.shot(S('10-home-te'));
} catch (error) {
  console.error(error.message);
  results.push(false);
} finally {
  await b.close();
}

const failed = results.filter((ok) => !ok).length;
console.log(
  `\n${results.length - failed}/${results.length} checks passed. Screenshots: ${SHOT_DIR}`,
);
process.exit(failed === 0 ? 0 : 1);
