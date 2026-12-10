import { createVilloraClient } from '@villora/api-client';
import { useQuery } from '@tanstack/react-query';
import { Platform } from 'react-native';

import { resolveApiBaseUrl } from './config';

export type ApiStatus =
  | { state: 'not-configured' }
  | { state: 'checking' }
  | { state: 'online'; databaseReady: boolean }
  | { state: 'offline' };

const REQUEST_TIMEOUT_MS = 3000;

const baseUrl = resolveApiBaseUrl({
  envBaseUrl: process.env.EXPO_PUBLIC_API_BASE_URL,
  isWeb: Platform.OS === 'web',
  isDev: __DEV__,
});

/** Calls only endpoints that exist today: health/live and health/ready. Never throws. */
export async function probeApi(url: string): Promise<{ online: boolean; databaseReady: boolean }> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);
  try {
    const client = createVilloraClient({ baseUrl: url });
    const live = await client.GET('/api/v1/health/live', { signal: controller.signal });
    if (!live.response.ok) {
      return { online: false, databaseReady: false };
    }
    const ready = await client.GET('/api/v1/health/ready', { signal: controller.signal });
    return { online: true, databaseReady: ready.response.ok };
  } catch {
    return { online: false, databaseReady: false };
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Server reachability for the About screen. The app never depends on this result: all content comes from
 * the demo source regardless, so an unreachable API changes only this status line.
 */
export function useApiStatus(): ApiStatus {
  const query = useQuery({
    queryKey: ['api', 'health', baseUrl ?? 'none'],
    queryFn: () => probeApi(baseUrl as string),
    enabled: baseUrl !== undefined,
    retry: false,
    refetchOnWindowFocus: false,
    staleTime: 30_000,
  });

  if (baseUrl === undefined) return { state: 'not-configured' };
  if (query.isPending) return { state: 'checking' };
  if (query.data?.online) return { state: 'online', databaseReady: query.data.databaseReady };
  return { state: 'offline' };
}
