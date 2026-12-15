// End-to-end check of connected sign-in in headless Chrome against a local API that serves the web export.
// Not part of CI (needs Chrome, PostgreSQL and a local persona).
//   EXPO_PUBLIC_API_BASE_URL=http://localhost:5080 pnpm --filter @villora/mobile web:export
//   dotnet run --project services/api/src/Villora.Api                       (Development, persona in user-secrets)
//   SIGNIN_PHONE=<synthetic number> SIGNIN_CODE=<synthetic code> node apps/mobile/scripts/smoke/sign-in-flow.mjs
// The number and code are local synthetic values; pass them through the environment, never commit them.
import { mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { launch } from './cdp.mjs';

const BASE = (process.env.BASE_URL ?? 'http://localhost:5080').replace(/\/$/, '');
const PHONE = process.env.SIGNIN_PHONE;
const CODE = process.env.SIGNIN_CODE;
if (!PHONE || !CODE) {
  console.error('Set SIGNIN_PHONE and SIGNIN_CODE to the local synthetic persona.');
  process.exit(2);
}
const SHOT_DIR = process.env.SHOT_DIR ?? join(tmpdir(), 'villora-smoke');
mkdirSync(SHOT_DIR, { recursive: true });
const S = (n) => join(SHOT_DIR, `signin-${n}.png`);

const results = [];
const check = (name, ok) => {
  results.push(ok);
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}`);
};

const b = await launch({ width: 1280, height: 860, port: 9335 });
// Replaces a field's text the way a user would: focus, select all, type.
const typeInto = async (label, text) => {
  await b.clickLabel(label);
  await b.evaluate(`document.querySelector('[aria-label=${JSON.stringify(label)}]').select()`);
  await b.send('Input.insertText', { text });
  await b.sleep(200);
  return b.evaluate(`document.querySelector('[aria-label=${JSON.stringify(label)}]').value`);
};

try {
  await b.goto(`${BASE}/`);
  await b.waitForText('Start the demo');
  await b.clickText('Start the demo');
  await b.waitForText('Choose a village');
  await b.clickLabel('Select Chintalapadu');
  await b.waitForText('Important notices');

  await b.goto(`${BASE}/sign-in`);
  await b.waitForText('Mobile number');
  check(
    'sign-in says it does not verify a real phone',
    await b.hasText('does not verify a real phone number'),
  );
  await b.shot(S('01-phone'));

  await typeInto('Mobile number', '12345');
  await b.clickText('Send code');
  await b.waitForText('Enter a 10-digit Indian mobile number');
  check('invalid number is explained and input is kept', true);

  await typeInto('Mobile number', PHONE);
  await b.clickText('Send code');
  await b.waitForText('Nothing was sent by SMS');
  check('code step shown after a valid number', true);

  await typeInto('Code', '000000');
  await b.clickText('Sign in');
  await b.waitForText('That code did not work');
  check('wrong code is rejected', true);
  const entered = await typeInto('Code', CODE);
  check('code field holds exactly the typed code', entered === CODE);
  await b.clickText('Sign in');
  await b.waitForText('Signed in at');
  check('correct code signs in and shows the account', await b.hasText('Signed in'));
  await b.shot(S('02-signed-in'));

  const jsCookies = await b.evaluate('document.cookie');
  check('session cookies are not readable by JavaScript', !/villora_/.test(jsCookies));

  await b.goto(`${BASE}/sign-in`);
  await b.waitForText('Signed in at');
  check('session survives a page reload', true);

  await b.clickText('Sign out');
  await b.waitForText('Mobile number');
  check('sign out returns to the sign-in form', true);
  await b.goto(`${BASE}/sign-in`);
  await b.waitForText('Mobile number');
  check('signed out after reload', !(await b.hasText('Signed in at')));
  await b.shot(S('03-signed-out'));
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
