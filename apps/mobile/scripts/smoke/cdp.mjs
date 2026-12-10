// Minimal Chrome DevTools Protocol driver with no dependencies, used by demo-flow.mjs.
// It drives a real headless Chrome with real mouse events. Needs Node 22+ (built-in WebSocket) and Chrome.
// Set CHROME_PATH if Chrome is not in the default macOS location.
import { Buffer } from 'node:buffer';
import { spawn } from 'node:child_process';
import { mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const CHROME =
  process.env.CHROME_PATH ?? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';

export async function launch({ width = 1440, height = 900, mobile = false, port = 9333 } = {}) {
  const profile = join(tmpdir(), `villora-smoke-chrome-${port}`);
  rmSync(profile, { recursive: true, force: true });
  const proc = spawn(
    CHROME,
    [
      '--headless=new',
      `--remote-debugging-port=${port}`,
      `--user-data-dir=${profile}`,
      '--no-first-run',
      '--no-default-browser-check',
      '--hide-scrollbars',
      `--window-size=${width},${height}`,
      'about:blank',
    ],
    { stdio: 'ignore' },
  );

  let target;
  for (let i = 0; i < 50 && !target; i++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
      target = list.find((t) => t.type === 'page');
    } catch {
      /* not up yet */
    }
    if (!target) await new Promise((r) => setTimeout(r, 200));
  }
  if (!target) throw new Error('Chrome did not start');

  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((res, rej) => {
    ws.onopen = res;
    ws.onerror = rej;
  });
  let id = 0;
  const pending = new Map();
  const logs = [];
  ws.onmessage = (m) => {
    const msg = JSON.parse(m.data);
    if (msg.id && pending.has(msg.id)) {
      const { res, rej } = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.error) rej(new Error(msg.error.message));
      else res(msg.result);
    } else if (
      msg.method === 'Runtime.consoleAPICalled' &&
      ['error', 'warning'].includes(msg.params.type)
    )
      logs.push(
        `${msg.params.type}: ${msg.params.args.map((a) => a.value ?? a.description).join(' ')}`,
      );
    else if (msg.method === 'Runtime.exceptionThrown')
      logs.push(
        `exception: ${msg.params.exceptionDetails.exception?.description ?? msg.params.exceptionDetails.text}`,
      );
  };
  const send = (method, params = {}) =>
    new Promise((res, rej) => {
      const i = ++id;
      pending.set(i, { res, rej });
      ws.send(JSON.stringify({ id: i, method, params }));
    });
  await send('Page.enable');
  await send('Runtime.enable');
  await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile });

  const evaluate = async (expression) => {
    const r = await send('Runtime.evaluate', {
      expression,
      returnByValue: true,
      awaitPromise: true,
    });
    if (r.exceptionDetails)
      throw new Error(r.exceptionDetails.exception?.description ?? 'evaluate failed');
    return r.result.value;
  };
  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  const api = {
    logs,
    send,
    evaluate,
    sleep,
    async goto(url) {
      await send('Page.navigate', { url });
      await sleep(800);
    },
    async text() {
      return evaluate(`(() => { const out=[]; const w=document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT); let n;
        while((n=w.nextNode())){ const p=n.parentElement; if(!p||p.closest('[inert]')||!p.checkVisibility({checkVisibilityCSS:true})) continue; const t=n.textContent.trim(); if(t) out.push(t); }
        return out.join('\\n'); })()`);
    },
    async waitForText(needle, timeout = 8000) {
      const end = Date.now() + timeout;
      while (Date.now() < end) {
        if ((await api.text()).includes(needle)) return true;
        await sleep(150);
      }
      throw new Error(
        `Timed out waiting for text: ${needle}\n--- page text ---\n${(await api.text()).slice(0, 600)}`,
      );
    },
    async hasText(needle) {
      return (await api.text()).includes(needle);
    },
    async rect(selector) {
      const pick = `[...document.querySelectorAll(${JSON.stringify(selector)})].find(e => !e.closest('[inert]') && e.checkVisibility())`;
      await evaluate(`(() => { const e = ${pick}; if (e) e.scrollIntoView({block:'center'}); })()`);
      await sleep(350); // let the scroll settle so hit-testing matches layout
      return evaluate(
        `(() => { const e = ${pick}; if (!e) return null; const r = e.getBoundingClientRect(); return {x:r.x+r.width/2,y:r.y+r.height/2,w:r.width,h:r.height}; })()`,
      );
    },
    async clickSelector(selector) {
      const r = await api.rect(selector);
      if (!r) throw new Error(`No element for ${selector}`);
      await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: r.x, y: r.y });
      await send('Input.dispatchMouseEvent', {
        type: 'mousePressed',
        x: r.x,
        y: r.y,
        button: 'left',
        clickCount: 1,
      });
      await send('Input.dispatchMouseEvent', {
        type: 'mouseReleased',
        x: r.x,
        y: r.y,
        button: 'left',
        clickCount: 1,
      });
      await sleep(350);
    },
    async clickLabel(label) {
      await api.clickSelector(`[aria-label=${JSON.stringify(label)}]`);
    },
    async clickText(text) {
      const found = await evaluate(
        `(() => { const els=[...document.querySelectorAll('[role=button],[role=radio],[role=checkbox],a')].filter(x=>!x.closest('[inert]') && x.checkVisibility() && x.innerText && x.innerText.includes(${JSON.stringify(text)})); els.sort((a,b)=>a.innerText.length-b.innerText.length); const e=els[0]; if(!e) return false; e.setAttribute('data-cdp-target','1'); return true; })()`,
      );
      if (!found) throw new Error(`No clickable element with text: ${text}`);
      await api.clickSelector('[data-cdp-target="1"]');
      await evaluate(
        `document.querySelectorAll('[data-cdp-target]').forEach(e=>e.removeAttribute('data-cdp-target'))`,
      );
    },
    async shot(path) {
      const r = await send('Page.captureScreenshot', { format: 'png' });
      writeFileSync(path, Buffer.from(r.data, 'base64'));
    },
    async resize(width, height, mobile = false) {
      await send('Emulation.setDeviceMetricsOverride', {
        width,
        height,
        deviceScaleFactor: 1,
        mobile,
      });
      await sleep(400);
    },
    async close() {
      try {
        ws.close();
      } catch {}
      proc.kill();
    },
  };
  return api;
}
export { mkdirSync };
