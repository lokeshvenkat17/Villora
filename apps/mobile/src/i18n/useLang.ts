import { useCallback } from 'react';
import { useTranslation } from 'react-i18next';

import type { Lang } from './languages';
import { pickLocalized, type LocalizedText, type PickedText } from './localized';

/** The current interface language. Re-renders when the user switches language. */
export function useLang(): Lang {
  const { i18n } = useTranslation();
  return i18n.language === 'te' ? 'te' : 'en';
}

/** Picks authored content in the reader's language, falling back (and flagging it) without translating. */
export function useLocalizer(): (text: LocalizedText) => PickedText {
  const lang = useLang();
  return useCallback((text: LocalizedText) => pickLocalized(text, lang), [lang]);
}
