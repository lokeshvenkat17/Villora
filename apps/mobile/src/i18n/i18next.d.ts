import 'i18next';

import type en from './locales/en.json';

// Makes `t('some.key')` a compile-time error when the key does not exist in the English resources.
// A unit test keeps the Telugu resources structurally identical.
declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'translation';
    resources: { translation: typeof en };
  }
}
