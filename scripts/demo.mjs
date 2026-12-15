#!/usr/bin/env node
// `pnpm demo`: starts the Villora API (Development, local PostgreSQL, user-secrets) and the web app together.
// Open http://localhost:8081. The web dev server forwards /api to the API (apps/mobile/metro.config.js).
// Stop with Ctrl+C; both processes are stopped.
// `pnpm demo -- --lan` also lets an Android phone on the same Wi-Fi reach the API at http://<this-computer-ip>:5080.
// Only do this on a trusted home network: the local fake sign-in is then reachable from that network.
import { spawn } from 'node:child_process';

const children = [];
const start = (name, command, args, options = {}) => {
  const child = spawn(command, args, { stdio: 'inherit', ...options });
  child.on('exit', (code) => {
    console.log(`[demo] ${name} exited (${code ?? 'signal'}). Stopping.`);
    stop(code ?? 0);
  });
  children.push(child);
  return child;
};

let stopping = false;
function stop(code) {
  if (stopping) return;
  stopping = true;
  for (const child of children) if (!child.killed) child.kill('SIGINT');
  setTimeout(() => process.exit(code), 500);
}
process.on('SIGINT', () => stop(0));
process.on('SIGTERM', () => stop(0));

const lan = process.argv.includes('--lan');
start(
  'api',
  'dotnet',
  ['run', '--project', 'services/api/src/Villora.Api', ...(lan ? ['--no-launch-profile'] : [])],
  {
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      ...(lan ? { ASPNETCORE_URLS: 'http://0.0.0.0:5080' } : {}),
    },
  },
);
start('web', 'pnpm', ['--filter', '@villora/mobile', 'web']);
