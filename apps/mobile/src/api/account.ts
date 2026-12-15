import type { components } from '@villora/api-client';
import { isWeb, request, setCsrfToken } from './http';
import * as nativeSession from './nativeSession';

export type Me = components['schemas']['MeResponse'];
export type SignInError = 'invalid_phone' | 'invalid_code' | 'throttled' | 'unavailable';

function errorFor(status: number, fallback: SignInError): SignInError {
  if (status === 429) return 'throttled';
  if (status === 0 || status >= 500 || status === 404) return 'unavailable';
  return fallback;
}

export async function startChallenge(
  phone: string,
): Promise<{ challengeId: string } | { error: SignInError }> {
  const result = await request<{ challengeId: string }>('POST', '/api/v1/auth/otp/challenges', {
    body: { phone },
  });
  return result.ok
    ? { challengeId: result.data.challengeId }
    : { error: errorFor(result.status, 'invalid_phone') };
}

/** Verifies the code, then starts a session with the transport of this platform. */
export async function verifyAndSignIn(
  challengeId: string,
  otp: string,
): Promise<{ ok: true } | { error: SignInError }> {
  const verified = await request<{ externalToken: string }>(
    'POST',
    `/api/v1/auth/otp/challenges/${encodeURIComponent(challengeId)}/verify`,
    { body: { otp } },
  );
  if (!verified.ok) return { error: errorFor(verified.status, 'invalid_code') };
  if (!isWeb) {
    return (await nativeSession.exchange(verified.data.externalToken))
      ? { ok: true }
      : { error: 'invalid_code' };
  }
  const exchanged = await request<{ csrfToken: string }>('POST', '/api/v1/auth/web/exchange', {
    body: { externalToken: verified.data.externalToken },
  });
  if (!exchanged.ok) return { error: errorFor(exchanged.status, 'invalid_code') };
  setCsrfToken(exchanged.data.csrfToken);
  return { ok: true };
}

/** The signed-in account, or null when signed out. */
export async function fetchMe(): Promise<Me | null> {
  const result = await request<Me>('GET', '/api/v1/me', { auth: true });
  if (result.ok) return result.data;
  if (result.status === 401) return null;
  throw new Error(result.problem.code);
}

export async function signOut(): Promise<void> {
  if (!isWeb) {
    await nativeSession.signOut();
    return;
  }
  try {
    await request('DELETE', '/api/v1/auth/sessions/current', { auth: true });
  } finally {
    setCsrfToken(null);
  }
}

export const meKey = ['session', 'me'] as const;
