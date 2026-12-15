import { createVilloraClient, type components } from '@villora/api-client';
import { Platform } from 'react-native';
import { resolveApiBaseUrl } from './config';

export type Me = components['schemas']['MeResponse'];

export type SignInError = 'invalid_phone' | 'invalid_code' | 'throttled' | 'unavailable';

const baseUrl = resolveApiBaseUrl({
  envBaseUrl: process.env.EXPO_PUBLIC_API_BASE_URL,
  isWeb: Platform.OS === 'web',
  isDev: __DEV__,
});

/**
 * Browser sign-in uses HttpOnly cookies set by the API, so it only works when the app is served from the API's own
 * address (same origin). Keys never reach JavaScript; only the CSRF token is kept, in memory.
 */
export function webSessionAvailable(): boolean {
  return (
    Platform.OS === 'web' &&
    baseUrl !== undefined &&
    typeof window !== 'undefined' &&
    window.location.origin === baseUrl
  );
}

export function sessionPartition(): string {
  return baseUrl ?? 'none';
}

const client = createVilloraClient({ baseUrl: baseUrl ?? '' });
let csrfToken: string | null = null;

/** Runs a protected browser request; if the CSRF context was reset, fetches a new token and retries once. */
async function withCsrf<T extends { response: Response }>(
  send: (headers: Record<string, string>) => Promise<T>,
): Promise<T> {
  const first = await send(await csrfHeaders());
  if (first.response.status !== 403) return first;
  csrfToken = null;
  return send(await csrfHeaders());
}

async function csrfHeaders(): Promise<Record<string, string>> {
  if (csrfToken === null) {
    const { data } = await client.GET('/api/v1/auth/csrf');
    csrfToken = data?.csrfToken ?? null;
  }
  return csrfToken ? { 'X-CSRF-Token': csrfToken } : {};
}

function errorFor(status: number, fallback: SignInError): SignInError {
  if (status === 429) return 'throttled';
  if (status >= 500 || status === 404) return 'unavailable';
  return fallback;
}

export async function startChallenge(
  phone: string,
): Promise<{ challengeId: string } | { error: SignInError }> {
  try {
    const { data, response } = await client.POST('/api/v1/auth/otp/challenges', {
      body: { phone },
    });
    if (data) return { challengeId: data.challengeId };
    return { error: errorFor(response.status, 'invalid_phone') };
  } catch {
    return { error: 'unavailable' };
  }
}

/** Verifies the code, then exchanges the one-use proof for a cookie session. */
export async function verifyAndSignIn(
  challengeId: string,
  otp: string,
): Promise<{ ok: true } | { error: SignInError }> {
  try {
    const verified = await client.POST('/api/v1/auth/otp/challenges/{challengeId}/verify', {
      params: { path: { challengeId } },
      body: { otp },
    });
    if (!verified.data) return { error: errorFor(verified.response.status, 'invalid_code') };
    // The one-use proof is consumed only after the CSRF check passes, so a retry can reuse it.
    const exchanged = await withCsrf((headers) =>
      client.POST('/api/v1/auth/web/exchange', {
        body: { externalToken: verified.data.externalToken },
        headers,
      }),
    );
    if (!exchanged.data) return { error: errorFor(exchanged.response.status, 'invalid_code') };
    csrfToken = exchanged.data.csrfToken;
    return { ok: true };
  } catch {
    return { error: 'unavailable' };
  }
}

/** The signed-in account, or null. Renews the session once if the short access cookie has expired. */
export async function fetchMe(): Promise<Me | null> {
  const first = await client.GET('/api/v1/me');
  if (first.data) return first.data;
  if (first.response.status !== 401) throw new Error(`me_${first.response.status}`);
  const renewed = await withCsrf((headers) => client.POST('/api/v1/auth/web/refresh', { headers }));
  if (!renewed.data) return null;
  csrfToken = renewed.data.csrfToken;
  const second = await client.GET('/api/v1/me');
  return second.data ?? null;
}

export async function signOut(): Promise<void> {
  try {
    await withCsrf((headers) => client.DELETE('/api/v1/auth/sessions/current', { headers }));
  } finally {
    csrfToken = null;
  }
}
