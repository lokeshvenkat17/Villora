import type { NextConfig } from 'next';

/**
 * ADR 0007: the admin console is a static export served from the API origin, so it has no server
 * runtime and cannot reach the database. It talks to the API under /api/v1 on the same origin.
 */
const nextConfig: NextConfig = {
  output: 'export',
  basePath: '/admin',
  trailingSlash: true,
  images: { unoptimized: true },
  reactStrictMode: true,
};

export default nextConfig;
