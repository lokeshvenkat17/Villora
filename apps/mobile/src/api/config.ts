/**
 * Where the Villora API lives, if anywhere. A public, non-secret value: it is compiled into the app
 * bundle, so it must never contain credentials.
 *
 * - `EXPO_PUBLIC_API_BASE_URL` wins when set (for example http://localhost:5080 for a local API).
 * - In a local web dev session it defaults to the API's development address.
 * - Otherwise there is no server: the app runs on demo data only.
 */
export type ApiConfigInput = {
  envBaseUrl: string | undefined;
  isWeb: boolean;
  isDev: boolean;
};

export const LOCAL_API_BASE_URL = 'http://localhost:5080';

export function resolveApiBaseUrl({
  envBaseUrl,
  isWeb,
  isDev,
}: ApiConfigInput): string | undefined {
  const trimmed = envBaseUrl?.trim();
  if (trimmed) {
    return trimmed.replace(/\/+$/, '');
  }
  return isWeb && isDev ? LOCAL_API_BASE_URL : undefined;
}
