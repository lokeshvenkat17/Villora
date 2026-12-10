import type { Lang } from './languages';

/** Events and notices are local to India. Instants are stored in UTC and shown in this zone. */
export const DISPLAY_TIME_ZONE = 'Asia/Kolkata';

function localeFor(lang: Lang): string {
  return lang === 'te' ? 'te-IN' : 'en-IN';
}

export function formatDate(iso: string, lang: Lang): string {
  return new Intl.DateTimeFormat(localeFor(lang), {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: DISPLAY_TIME_ZONE,
  }).format(new Date(iso));
}

export function formatDateWithWeekday(iso: string, lang: Lang): string {
  return new Intl.DateTimeFormat(localeFor(lang), {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    timeZone: DISPLAY_TIME_ZONE,
  }).format(new Date(iso));
}

export function formatTime(iso: string, lang: Lang): string {
  return new Intl.DateTimeFormat(localeFor(lang), {
    hour: 'numeric',
    minute: '2-digit',
    timeZone: DISPLAY_TIME_ZONE,
  }).format(new Date(iso));
}

/** Day and month only, for compact date badges. */
export function formatDayMonth(iso: string, lang: Lang): { day: string; month: string } {
  const date = new Date(iso);
  const options = { timeZone: DISPLAY_TIME_ZONE } as const;
  return {
    day: new Intl.DateTimeFormat(localeFor(lang), { ...options, day: 'numeric' }).format(date),
    month: new Intl.DateTimeFormat(localeFor(lang), { ...options, month: 'short' }).format(date),
  };
}
