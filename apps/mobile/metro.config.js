// Metro config: Expo defaults, plus a development-only proxy so the web app on http://localhost:8081 can call the
// Villora API on the same origin. Browser session cookies are never sent across origins, so without this proxy
// sign-in and ordering could not work from the dev server. The Host header is kept, so the API's same-origin
// (Origin) check sees http://localhost:8081 on both sides. Not used by native builds or static exports.
const http = require('node:http');
const { getDefaultConfig } = require('expo/metro-config');

const config = getDefaultConfig(__dirname);
const target = new URL(process.env.VILLORA_API_PROXY ?? 'http://localhost:5080');

config.server = {
  ...config.server,
  enhanceMiddleware: (middleware) => (req, res, next) => {
    if (!req.url || !req.url.startsWith('/api/')) {
      middleware(req, res, next);
      return;
    }
    const upstream = http.request(
      {
        hostname: target.hostname,
        port: target.port,
        path: req.url,
        method: req.method,
        headers: req.headers,
      },
      (answer) => {
        res.writeHead(answer.statusCode ?? 502, answer.headers);
        answer.pipe(res);
      },
    );
    upstream.on('error', () => {
      if (!res.headersSent) {
        res.writeHead(502, { 'Content-Type': 'application/problem+json' });
      }
      res.end(
        JSON.stringify({
          status: 502,
          code: 'api_unreachable',
          title: 'The Villora API is not running',
        }),
      );
    });
    req.pipe(upstream);
  },
};

module.exports = config;
