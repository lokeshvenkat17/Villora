import type { Lang } from './languages';

/** Text authored in one or both interface languages. At least one language must be present. */
export type LocalizedText = Partial<Record<Lang, string>>;

export type PickedText = {
  text: string;
  /** The language the text is actually written in. */
  lang: Lang;
  /** True when the preferred language was unavailable and the other one is shown. */
  isFallback: boolean;
};

/**
 * Chooses authored content for the reader without translating it. If the preferred language is missing,
 * the other language is shown and flagged so the UI can say so (D14, D15: no machine translation).
 */
export function pickLocalized(text: LocalizedText, preferred: Lang): PickedText {
  const direct = text[preferred];
  if (direct) {
    return { text: direct, lang: preferred, isFallback: false };
  }
  const other: Lang = preferred === 'en' ? 'te' : 'en';
  const fallback = text[other];
  if (fallback) {
    return { text: fallback, lang: other, isFallback: true };
  }
  return { text: '', lang: preferred, isFallback: false };
}
