import { formatDateWithWeekday } from '../../i18n/format';
import { LANGUAGES } from '../../i18n/languages';
import type { LocalizedText } from '../../i18n/localized';

const IST_OFFSET_MINUTES = 330;

/**
 * UTC instant for "N days from today at HH:mm India time". Fixtures describe dates relative to the
 * demo clock so sample events are always upcoming and notices always look current.
 */
export function istInstant(now: Date, dayOffset: number, time = '00:00'): string {
  const shifted = new Date(now.getTime() + IST_OFFSET_MINUTES * 60_000);
  const [hours = 0, minutes = 0] = time.split(':').map(Number);
  const utc = Date.UTC(
    shifted.getUTCFullYear(),
    shifted.getUTCMonth(),
    shifted.getUTCDate() + dayOffset,
    hours,
    minutes,
  );
  return new Date(utc - IST_OFFSET_MINUTES * 60_000).toISOString();
}

const DATE_TOKEN = /\{date:([+-]?\d+)\}/g;

/**
 * Replaces `{date:+2}` with the weekday and date two days from today, in each language, so static
 * sample text never contradicts the computed dates.
 */
export function expandDateTokens(text: LocalizedText, now: Date): LocalizedText {
  const out: LocalizedText = {};
  for (const lang of LANGUAGES) {
    const value = text[lang];
    if (value === undefined) continue;
    out[lang] = value.replace(DATE_TOKEN, (_match, offset: string) =>
      formatDateWithWeekday(istInstant(now, Number(offset), '12:00'), lang),
    );
  }
  return out;
}
