import { getLocales } from 'expo-localization';

export const LANGUAGES = ['en', 'te'] as const;
export type Lang = (typeof LANGUAGES)[number];

export function isLang(value: unknown): value is Lang {
  return typeof value === 'string' && (LANGUAGES as readonly string[]).includes(value);
}

/** The device language if supported, otherwise English. Never throws: it is a convenience default. */
export function detectDeviceLanguage(): Lang {
  try {
    const code = getLocales()[0]?.languageCode ?? undefined;
    return isLang(code) ? code : 'en';
  } catch {
    return 'en';
  }
}
