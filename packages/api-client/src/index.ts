import createClient, { type ClientOptions } from 'openapi-fetch';
import type { paths } from './generated/schema';

export type { components, paths } from './generated/schema';

/**
 * Typed client for the Villora API. Types come entirely from contracts/openapi/villora-v1.json via
 * `pnpm gen:api-client`; there are no handwritten DTOs. Pass `baseUrl` explicitly: the mobile app
 * and the same-origin admin console differ.
 */
export function createVilloraClient(options: ClientOptions) {
  return createClient<paths>(options);
}
