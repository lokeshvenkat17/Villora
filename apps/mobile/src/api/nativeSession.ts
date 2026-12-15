import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';

/**
 * Android/iOS session keys (ADR 0008). The access key lives only in memory; the rotating refresh key lives only
 * in the OS-backed secure store. Neither is ever written to AsyncStorage, the query cache or logs. Not used on web,
 * where the API keeps the keys in HttpOnly cookies.
 */
const REFRESH_KEY = 'villora.session.refresh';
const base = (process.env.EXPO_PUBLIC_API_BASE_URL ?? '').trim().replace(/\/+$/, '');

type Access = { key: string; expiresAt: number };
let access: Access | null = null;
let refreshing: Promise<boolean> | null = null;

type NativeSessionResponse = { accessToken: string; expiresIn: number; refreshToken: string };

async function store(session: NativeSessionResponse): Promise<void> {
  // Renew a little early so a request never leaves with an expiring key.
  access = { key: session.accessToken, expiresAt: Date.now() + (session.expiresIn - 30) * 1000 };
  await SecureStore.setItemAsync(REFRESH_KEY, session.refreshToken);
}

export async function clear(): Promise<void> {
  access = null;
  if (Platform.OS !== 'web') await SecureStore.deleteItemAsync(REFRESH_KEY);
}

/** Exchanges a one-use sign-in proof for a session. */
export async function exchange(proof: string): Promise<boolean> {
  const response = await fetch(`${base}/api/v1/auth/external/exchange`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ externalToken: proof }),
  });
  if (!response.ok) return false;
  await store((await response.json()) as NativeSessionResponse);
  return true;
}

/** Rotates both keys. A spent or revoked refresh key ends the session on this device. Serialized. */
export function refresh(): Promise<boolean> {
  refreshing ??= (async () => {
    try {
      const refreshToken = await SecureStore.getItemAsync(REFRESH_KEY);
      if (!refreshToken) return false;
      const response = await fetch(`${base}/api/v1/auth/sessions/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify({ refreshToken }),
      });
      if (!response.ok) {
        if (response.status === 401) await clear();
        return false;
      }
      await store((await response.json()) as NativeSessionResponse);
      return true;
    } catch {
      return false;
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

/** A usable access key, renewing it first if needed; null when signed out. */
export async function accessKey(): Promise<string | null> {
  if (Platform.OS === 'web') return null;
  if (access && access.expiresAt > Date.now()) return access.key;
  return (await refresh()) ? (access?.key ?? null) : null;
}

export async function signOut(): Promise<void> {
  const key = access?.key;
  try {
    if (key) {
      await fetch(`${base}/api/v1/auth/sessions/current`, {
        method: 'DELETE',
        headers: { Authorization: `Bearer ${key}` },
      });
    }
  } finally {
    await clear();
  }
}
