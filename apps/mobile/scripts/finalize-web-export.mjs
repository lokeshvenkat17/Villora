#!/usr/bin/env node
// After `expo export --platform web`: make the single-page build deployable on any static host.
// Hosts such as GitHub Pages serve 404.html for unknown paths, so a copy of index.html there lets
// deep links (for example /events) load the app instead of a 404 page.
import { copyFileSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { join, resolve } from 'node:path';

const dist = resolve(fileURLToPath(new URL('../dist', import.meta.url)));
const index = join(dist, 'index.html');
if (!existsSync(index)) {
  console.error(`Expected ${index}. Did the export succeed?`);
  process.exit(1);
}
copyFileSync(index, join(dist, '404.html'));
console.log('Wrote dist/404.html (single-page fallback).');
