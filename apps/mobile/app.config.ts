import type { ExpoConfig } from 'expo/config';

/**
 * Build-time application identity (ADR 0006). Package identifiers, signing, deep-link schemes and
 * push identity are fixed per build; runtime-safe branding is a later slice (task 1.9).
 *
 * The Android/iOS identifier is derived from the owner's GitHub namespace because no domain is owned
 * (ADR 0007 forbids buying one). It is acceptable for direct-installed preview builds. Change it
 * before any store release: identifiers cannot change once published.
 */
const APPLICATION_ID = 'io.github.lokeshvenkat17.villora';

// Reference palette (steering: ux-accessibility). Splash and web theme reuse it.
const PRIMARY = '#176B45';
const BACKGROUND = '#F7FBF4';

// Android blocks plain http:// by default. A preview build that talks to an API on the local network
// (EXPO_PUBLIC_API_BASE_URL=http://<computer-ip>:5080) needs cleartext allowed; an https:// API never does.
const API_BASE_URL = process.env.EXPO_PUBLIC_API_BASE_URL ?? '';
const CLEARTEXT_API = API_BASE_URL.startsWith('http://');

const config: ExpoConfig = {
  name: 'Villora',
  slug: 'villora',
  scheme: 'villora',
  version: '0.1.0',
  orientation: 'default',
  icon: './assets/images/icon.png',
  android: {
    package: APPLICATION_ID,
    versionCode: 1,
    // Least privilege: the app needs only INTERNET. These are added by default tooling and are unused.
    // (Debug/development builds still get the overlay permission from React Native's debug manifest.)
    blockedPermissions: [
      'android.permission.SYSTEM_ALERT_WINDOW',
      'android.permission.READ_EXTERNAL_STORAGE',
      'android.permission.WRITE_EXTERNAL_STORAGE',
      'android.permission.VIBRATE',
      // expo-secure-store adds these for optional biometric unlock, which Villora does not use.
      'android.permission.USE_BIOMETRIC',
      'android.permission.USE_FINGERPRINT',
    ],
    adaptiveIcon: {
      foregroundImage: './assets/images/adaptive-icon.png',
      backgroundColor: PRIMARY,
    },
  },
  ios: {
    bundleIdentifier: APPLICATION_ID,
    supportsTablet: true,
  },
  web: {
    // A single-page build: any static file host can serve it with an index.html fallback.
    bundler: 'metro',
    output: 'single',
    name: 'Villora',
    shortName: 'Villora',
    description:
      'Villora preview for Narayanavanam and Nagari mandals: village notices and daily needs.',
    lang: 'en',
    themeColor: PRIMARY,
    backgroundColor: BACKGROUND,
    favicon: './assets/images/favicon.png',
  },
  plugins: [
    'expo-router',
    'expo-secure-store',
    ['expo-build-properties', { android: { usesCleartextTraffic: CLEARTEXT_API } }],
    [
      'expo-splash-screen',
      {
        image: './assets/images/splash-icon.png',
        imageWidth: 160,
        resizeMode: 'contain',
        backgroundColor: BACKGROUND,
      },
    ],
  ],
  experiments: {
    typedRoutes: true,
  },
  extra: {
    // development | preview. Set by eas.json or the apk:* scripts. Never put secrets here:
    // everything in `extra` is readable from the installed app.
    buildProfile: process.env.VILLORA_BUILD_PROFILE ?? 'development',
  },
};

export default config;
