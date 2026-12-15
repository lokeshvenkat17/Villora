import { Platform } from 'react-native';
import * as nativeSession from './nativeSession';

/**
 * One request helper for web and Android.
 *
 * - Web talks to the same origin it was loaded from (the API serves the app, or the dev server forwards `/api`).
 *   Session keys live in HttpOnly cookies; this file only adds the CSRF token to unsafe requests.
 * - Android talks to `EXPO_PUBLIC_API_BASE_URL` and sends `Authorization: Bearer` with an access key held in
 *   memory; the refresh key stays in SecureStore (see nativeSession.ts).
 *
 * A 401 on a signed-in request renews the session once and retries; it never loops.
 */
export const isWeb = Platform.OS === 'web';

const nativeBase = (process.env.EXPO_PUBLIC_API_BASE_URL ?? '').trim().replace(/\/+$/, '');

export function apiConfigured(): boolean {
  return isWeb || nativeBase.length > 0;
}

export function apiUrl(path: string): string {
  return isWeb ? path : `${nativeBase}${path}`;
}

export type ApiProblem = { code: string; errors?: Record<string, string[]> };

export type ApiResult<T> =
  { ok: true; status: number; data: T } | { ok: false; status: number; problem: ApiProblem };

type Options = {
  body?: unknown;
  headers?: Record<string, string>;
  /** Attach the session (cookies are always sent on web; this adds bearer keys on Android). */
  auth?: boolean;
  language?: string;
};

let csrfToken: string | null = null;

async function webCsrf(): Promise<string | null> {
  if (csrfToken === null) {
    const response = await fetch('/api/v1/auth/csrf', { credentials: 'same-origin' });
    if (response.ok) csrfToken = ((await response.json()) as { csrfToken: string }).csrfToken;
  }
  return csrfToken;
}

export function setCsrfToken(token: string | null): void {
  csrfToken = token;
}

async function send(method: string, path: string, options: Options): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json', ...options.headers };
  if (options.body !== undefined) headers['Content-Type'] = 'application/json';
  if (options.language) headers['Accept-Language'] = options.language;
  if (isWeb && method !== 'GET') {
    const token = await webCsrf();
    if (token) headers['X-CSRF-Token'] = token;
  }
  if (!isWeb && options.auth) {
    const access = await nativeSession.accessKey();
    if (access) headers.Authorization = `Bearer ${access}`;
  }
  return fetch(apiUrl(path), {
    method,
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
    credentials: isWeb ? 'same-origin' : 'omit',
  });
}

async function parse<T>(response: Response): Promise<ApiResult<T>> {
  const text = await response.text();
  const json: unknown = text ? JSON.parse(text) : null;
  if (response.ok) return { ok: true, status: response.status, data: json as T };
  const problem = (json ?? {}) as Partial<ApiProblem>;
  return {
    ok: false,
    status: response.status,
    problem: { code: problem.code ?? `http_${response.status}`, errors: problem.errors },
  };
}

/** Renews the session once. Web: rotate cookies. Android: rotate keys from SecureStore. */
export async function renewSession(): Promise<boolean> {
  if (!isWeb) return nativeSession.refresh();
  const response = await send('POST', '/api/v1/auth/web/refresh', {});
  if (!response.ok) return false;
  setCsrfToken(((await response.json()) as { csrfToken: string }).csrfToken);
  return true;
}

export async function request<T>(
  method: string,
  path: string,
  options: Options = {},
): Promise<ApiResult<T>> {
  try {
    let response = await send(method, path, options);
    if (isWeb && response.status === 403) {
      // The CSRF context can reset (API restart, sign-out elsewhere): get a fresh token and retry once.
      const peek = await response
        .clone()
        .json()
        .catch(() => null);
      if ((peek as ApiProblem | null)?.code === 'csrf_failed') {
        setCsrfToken(null);
        response = await send(method, path, options);
      }
    }
    if (response.status === 401 && options.auth && (await renewSession())) {
      response = await send(method, path, options);
    }
    return await parse<T>(response);
  } catch {
    return { ok: false, status: 0, problem: { code: 'network_error' } };
  }
}

/** For TanStack Query: resolve the data or throw so the query shows its error state. */
export async function get<T>(path: string, options: Options = {}): Promise<T> {
  const result = await request<T>('GET', path, options);
  if (!result.ok) throw new ApiError(result.status, result.problem);
  return result.data;
}

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly problem: ApiProblem,
  ) {
    super(problem.code);
  }
}

/**
 * A unique key for retry-safe writes (Idempotency-Key). It only has to be unique per attempt, not secret, so a
 * time-and-random fallback is fine where Web Crypto is unavailable.
 */
export function newIdempotencyKey(): string {
  const bytes = new Uint8Array(16);
  if (typeof globalThis.crypto?.getRandomValues === 'function') {
    globalThis.crypto.getRandomValues(bytes);
  } else {
    for (let i = 0; i < bytes.length; i++) bytes[i] = Math.floor(Math.random() * 256);
  }
  return (
    Date.now().toString(16) + Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('')
  );
}
