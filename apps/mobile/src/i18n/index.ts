import { createInstance } from 'i18next';
import { initReactI18next } from 'react-i18next';

import { detectDeviceLanguage } from './languages';
import en from './locales/en.json';
import te from './locales/te.json';

export const resources = {
  en: { translation: en },
  te: { translation: te },
} as const;

const i18n = createInstance();

// Inline resources make initialization synchronous, so the first render already has strings.
void i18n.use(initReactI18next).init({
  resources,
  lng: detectDeviceLanguage(),
  fallbackLng: 'en',
  supportedLngs: ['en', 'te'],
  interpolation: { escapeValue: false }, // React Native escapes output itself.
  initAsync: false,
});

export default i18n;
