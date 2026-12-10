import en from '../src/i18n/locales/en.json';
import te from '../src/i18n/locales/te.json';
import { pickLocalized } from '../src/i18n/localized';

type Tree = { [key: string]: string | Tree };

function flatten(tree: Tree, prefix = ''): Record<string, string> {
  const out: Record<string, string> = {};
  for (const [key, value] of Object.entries(tree)) {
    const path = prefix ? `${prefix}.${key}` : key;
    if (typeof value === 'string') out[path] = value;
    else Object.assign(out, flatten(value, path));
  }
  return out;
}

const placeholders = (text: string) => [...text.matchAll(/\{\{(\w+)\}\}/g)].map((m) => m[1]).sort();
const TELUGU_SCRIPT = /[\u0C00-\u0C7F]/;

// Brand name and language names are intentionally identical in both languages.
const SAME_IN_BOTH = new Set(['app.name', 'languages.en', 'languages.te']);

describe('translation resources', () => {
  const english = flatten(en as Tree);
  const telugu = flatten(te as Tree);

  it('have exactly the same keys in English and Telugu', () => {
    expect(Object.keys(telugu).sort()).toEqual(Object.keys(english).sort());
  });

  it('have no empty strings', () => {
    for (const [key, value] of [...Object.entries(english), ...Object.entries(telugu)]) {
      expect({ key, empty: value.trim() === '' }).toEqual({ key, empty: false });
    }
  });

  it('use the same interpolation placeholders in both languages', () => {
    for (const key of Object.keys(english)) {
      expect({ key, placeholders: placeholders(telugu[key] ?? '') }).toEqual({
        key,
        placeholders: placeholders(english[key] ?? ''),
      });
    }
  });

  it('contain Telugu script in every Telugu string except brand and language names', () => {
    for (const [key, value] of Object.entries(telugu)) {
      if (SAME_IN_BOTH.has(key)) continue;
      expect({ key, hasTelugu: TELUGU_SCRIPT.test(value) }).toEqual({ key, hasTelugu: true });
    }
  });

  it('keeps English strings free of Telugu script', () => {
    for (const [key, value] of Object.entries(english)) {
      if (key === 'languages.te') continue;
      expect({ key, hasTelugu: TELUGU_SCRIPT.test(value) }).toEqual({ key, hasTelugu: false });
    }
  });
});

describe('pickLocalized', () => {
  it('returns the preferred language when present', () => {
    expect(pickLocalized({ en: 'Hello', te: 'నమస్తే' }, 'te')).toEqual({
      text: 'నమస్తే',
      lang: 'te',
      isFallback: false,
    });
  });

  it('falls back to the other language and flags it instead of translating', () => {
    expect(pickLocalized({ en: 'Only English' }, 'te')).toEqual({
      text: 'Only English',
      lang: 'en',
      isFallback: true,
    });
  });

  it('returns empty text when nothing is authored', () => {
    expect(pickLocalized({}, 'en').text).toBe('');
  });
});
