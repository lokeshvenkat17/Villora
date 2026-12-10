import { createDemoContentSource } from '../src/data/demo';
import { expandDateTokens, istInstant } from '../src/data/demo/resolve';
import { isActive } from '../src/data/source';
import { DIRECTORY_CATEGORIES } from '../src/data/types';

// Fixed clock: 2026-11-23 10:00 UTC = 15:30 India time.
const NOW = new Date('2026-11-23T10:00:00Z');
const source = createDemoContentSource(NOW);
const TELUGU_SCRIPT = /[\u0C00-\u0C7F]/;

const allText = (value: unknown): string[] =>
  typeof value === 'string'
    ? [value]
    : value && typeof value === 'object'
      ? Object.values(value).flatMap(allText)
      : [];

describe('istInstant', () => {
  it('resolves day offsets and clock times in India time', () => {
    expect(istInstant(NOW, 0, '10:30')).toBe('2026-11-23T05:00:00.000Z');
    expect(istInstant(NOW, 3, '00:00')).toBe('2026-11-25T18:30:00.000Z');
    expect(istInstant(NOW, -1, '16:00')).toBe('2026-11-22T10:30:00.000Z');
  });

  it('uses the India calendar date, not the UTC date, near midnight', () => {
    // 20:00 UTC on 23 Nov is already 01:30 on 24 Nov in India.
    const lateUtc = new Date('2026-11-23T20:00:00Z');
    expect(istInstant(lateUtc, 0, '09:00')).toBe('2026-11-24T03:30:00.000Z');
  });
});

describe('expandDateTokens', () => {
  it('replaces date tokens in each language', () => {
    const out = expandDateTokens({ en: 'On {date:+2}', te: '{date:+2} న' }, NOW);
    expect(out.en).toContain('Wednesday');
    expect(out.en).toContain('25 November');
    expect(out.te).not.toContain('{date');
  });

  it('leaves absent languages absent', () => {
    expect(expandDateTokens({ en: 'x' }, NOW).te).toBeUndefined();
  });
});

describe('demo content source', () => {
  const villages = source.villages();

  it('is clearly a demo source', () => {
    expect(source.kind).toBe('demo');
  });

  it('has two fictional villages with full hierarchy in both languages', () => {
    expect(villages).toHaveLength(2);
    for (const v of villages) {
      for (const field of [v.name, v.subdistrict, v.district, v.state, v.description]) {
        expect(field.en).toBeTruthy();
        expect(field.te && TELUGU_SCRIPT.test(field.te)).toBe(true);
      }
    }
  });

  it.each(villages.map((v) => v.id))('village %s has content for every Phase 1 demo area', (id) => {
    expect(source.posts(id).length).toBeGreaterThanOrEqual(5);
    expect(source.announcements(id).length).toBeGreaterThanOrEqual(3);
    expect(source.events(id).length).toBeGreaterThanOrEqual(3);
    const categories = new Set(source.directory(id).map((d) => d.category));
    for (const c of DIRECTORY_CATEGORIES) expect(categories.has(c)).toBe(true);
  });

  it('has unique IDs across all content', () => {
    const ids = villages.flatMap((v) => [
      ...source.posts(v.id).map((p) => p.id),
      ...source.announcements(v.id).map((a) => a.id),
      ...source.events(v.id).map((e) => e.id),
      ...source.directory(v.id).map((d) => d.id),
    ]);
    expect(new Set(ids).size).toBe(ids.length);
  });

  it('keeps every item inside its own village', () => {
    for (const v of villages) {
      expect(source.posts(v.id).every((p) => p.villageId === v.id)).toBe(true);
      expect(source.events(v.id).every((e) => e.villageId === v.id)).toBe(true);
    }
  });

  it('writes Telugu posts in Telugu script and English posts without it', () => {
    for (const v of villages) {
      for (const p of source.posts(v.id)) {
        expect(TELUGU_SCRIPT.test(p.body)).toBe(p.language === 'te');
      }
    }
  });

  it('includes both Telugu and English authored posts', () => {
    const languages = new Set(villages.flatMap((v) => source.posts(v.id).map((p) => p.language)));
    expect(languages).toEqual(new Set(['en', 'te']));
  });

  it('always has upcoming events with end after start, in India time', () => {
    for (const v of villages) {
      for (const e of source.events(v.id)) {
        expect(new Date(e.startsAt).getTime()).toBeGreaterThan(NOW.getTime());
        expect(new Date(e.endsAt).getTime()).toBeGreaterThan(new Date(e.startsAt).getTime());
        expect(e.timeZone).toBe('Asia/Kolkata');
      }
    }
  });

  it('sorts events soonest first', () => {
    for (const v of villages) {
      const starts = source.events(v.id).map((e) => e.startsAt);
      expect([...starts].sort()).toEqual(starts);
    }
  });

  it('contains no Critical alerts (excluded from the preview)', () => {
    for (const v of villages) {
      for (const a of source.announcements(v.id)) {
        expect(['important', 'general']).toContain(a.priority);
      }
    }
  });

  it('has an English-only notice to exercise the language fallback', () => {
    const englishOnly = villages
      .flatMap((v) => source.announcements(v.id))
      .filter((a) => a.title.te === undefined);
    expect(englishOnly.length).toBeGreaterThan(0);
  });

  it('has a notice with a correction history', () => {
    const corrected = villages
      .flatMap((v) => source.announcements(v.id))
      .filter((a) => a.correction);
    expect(corrected.length).toBeGreaterThan(0);
    for (const a of corrected) {
      expect(new Date(a.correction!.correctedAt).getTime()).toBeGreaterThan(
        new Date(a.publishedAt).getTime(),
      );
    }
  });

  it('puts active important notices before everything else in the feed', () => {
    for (const v of villages) {
      const feed = source.feed(v.id);
      const firstOrdinary = feed.findIndex(
        (i) => i.kind !== 'announcement' || i.announcement.priority !== 'important',
      );
      const lastImportant = feed
        .map((i) => i.kind === 'announcement' && i.announcement.priority === 'important')
        .lastIndexOf(true);
      expect(lastImportant).toBeLessThan(firstOrdinary);
    }
  });

  it('drops expired notices from the feed but keeps open-ended ones active', () => {
    const later = createDemoContentSource(new Date('2027-06-01T00:00:00Z'));
    for (const v of villages) {
      const feedIds = later
        .feed(v.id)
        .filter((i) => i.kind === 'announcement')
        .map((i) => i.id);
      for (const a of later.announcements(v.id)) {
        expect(feedIds.includes(a.id)).toBe(isActive(a, later.now));
      }
    }
  });

  it('builds notifications that reference real items', () => {
    for (const v of villages) {
      for (const n of source.notifications(v.id)) {
        const exists =
          n.kind === 'announcement' ? source.announcement(n.refId) : source.event(n.refId);
        expect(exists).toBeDefined();
      }
    }
  });

  it('contains no real personal data: no emails, links or phone-number shapes', () => {
    const everything = villages.flatMap((v) => [
      ...allText(source.posts(v.id)),
      ...allText(source.announcements(v.id)),
      ...allText(source.events(v.id)),
      ...allText(source.directory(v.id)),
    ]);
    for (const text of everything) {
      expect(text).not.toMatch(/@[\w.-]+\.\w+/);
      expect(text).not.toMatch(/https?:\/\//i);
      expect(text).not.toMatch(/(?<!\d)(\+?91[\s-]?)?[6-9]\d{9}(?!\d)/);
    }
  });

  it('marks every sample organization as Demo', () => {
    for (const v of villages) {
      for (const a of source.announcements(v.id)) expect(a.issuer.en).toMatch(/\(Demo\)/);
      for (const e of source.events(v.id)) expect(e.organizer.en).toMatch(/\(Demo\)/);
    }
  });
});
