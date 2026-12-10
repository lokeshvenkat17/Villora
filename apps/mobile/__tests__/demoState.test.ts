import {
  MAX_DRAFTS,
  MAX_DRAFT_LENGTH,
  initialState,
  isDraftBodyValid,
  reducer,
  sanitizeState,
  type DemoState,
  type Draft,
} from '../src/state/demoState';

const VILLAGES = ['chintalapadu', 'sundarapuram'];
const draft = (id: string, body = 'hello', villageId = 'chintalapadu'): Draft => ({
  id,
  villageId,
  category: 'discussion',
  language: 'en',
  body,
  createdAt: '2026-11-23T10:00:00.000Z',
});

describe('reducer', () => {
  const base = initialState('en');

  it('starts not onboarded with no village', () => {
    expect(base.onboarded).toBe(false);
    expect(base.villageId).toBeNull();
  });

  it('completes onboarding with the chosen village', () => {
    const next = reducer(base, { type: 'completeOnboarding', villageId: 'chintalapadu' });
    expect(next).toMatchObject({ onboarded: true, villageId: 'chintalapadu' });
  });

  it('switches village without touching other state', () => {
    const onboarded = reducer(base, { type: 'completeOnboarding', villageId: 'chintalapadu' });
    const withRsvp = reducer(onboarded, { type: 'setRsvp', eventId: 'e1', status: 'going' });
    const next = reducer(withRsvp, { type: 'selectVillage', villageId: 'sundarapuram' });
    expect(next.villageId).toBe('sundarapuram');
    expect(next.rsvps).toEqual({ e1: 'going' });
  });

  it('toggles a reaction on and off', () => {
    const on = reducer(base, { type: 'toggleReaction', postId: 'p1' });
    expect(on.reactions).toEqual(['p1']);
    expect(reducer(on, { type: 'toggleReaction', postId: 'p1' }).reactions).toEqual([]);
  });

  it('sets, changes and clears an RSVP', () => {
    const going = reducer(base, { type: 'setRsvp', eventId: 'e1', status: 'going' });
    const interested = reducer(going, { type: 'setRsvp', eventId: 'e1', status: 'interested' });
    expect(interested.rsvps).toEqual({ e1: 'interested' });
    expect(reducer(interested, { type: 'setRsvp', eventId: 'e1', status: null }).rsvps).toEqual({});
  });

  it('marks notifications read without duplicates', () => {
    const once = reducer(base, { type: 'markRead', ids: ['a', 'b'] });
    expect(reducer(once, { type: 'markRead', ids: ['b', 'c'] }).readNotifications).toEqual([
      'a',
      'b',
      'c',
    ]);
  });

  it('saves drafts newest first, trims text, and caps the count', () => {
    let state: DemoState = base;
    for (let i = 0; i < MAX_DRAFTS + 5; i++) {
      state = reducer(state, { type: 'saveDraft', draft: draft(`d${i}`, `  note ${i}  `) });
    }
    expect(state.drafts).toHaveLength(MAX_DRAFTS);
    expect(state.drafts[0]?.id).toBe(`d${MAX_DRAFTS + 4}`);
    expect(state.drafts[0]?.body).toBe(`note ${MAX_DRAFTS + 4}`);
  });

  it('rejects empty and oversized drafts', () => {
    expect(reducer(base, { type: 'saveDraft', draft: draft('x', '   ') })).toBe(base);
    expect(
      reducer(base, { type: 'saveDraft', draft: draft('x', 'a'.repeat(MAX_DRAFT_LENGTH + 1)) }),
    ).toBe(base);
  });

  it('deletes a draft', () => {
    const one = reducer(base, { type: 'saveDraft', draft: draft('d1') });
    expect(reducer(one, { type: 'deleteDraft', id: 'd1' }).drafts).toEqual([]);
  });

  it('resets everything', () => {
    const dirty = reducer(
      reducer(base, { type: 'completeOnboarding', villageId: 'chintalapadu' }),
      {
        type: 'toggleReaction',
        postId: 'p',
      },
    );
    expect(reducer(dirty, { type: 'reset', language: 'te' })).toEqual(initialState('te'));
  });
});

describe('isDraftBodyValid', () => {
  it('classifies empty, ok and too long', () => {
    expect(isDraftBodyValid('  ')).toBe('empty');
    expect(isDraftBodyValid('hi')).toBe('ok');
    expect(isDraftBodyValid('a'.repeat(MAX_DRAFT_LENGTH + 1))).toBe('tooLong');
  });
});

describe('sanitizeState (stored data is untrusted)', () => {
  const valid: DemoState = {
    ...initialState('te'),
    onboarded: true,
    villageId: 'sundarapuram',
    reactions: ['p1'],
    rsvps: { e1: 'going' },
    readNotifications: ['n1'],
    drafts: [draft('d1', 'ok', 'sundarapuram')],
  };

  it('round-trips valid state', () => {
    expect(sanitizeState(JSON.parse(JSON.stringify(valid)), 'en', VILLAGES)).toEqual(valid);
  });

  it.each([null, undefined, 42, 'text', [], {}, { version: 99 }])(
    'falls back to defaults for %p',
    (raw) => {
      expect(sanitizeState(raw, 'en', VILLAGES)).toEqual(initialState('en'));
    },
  );

  it('forgets an unknown village and the onboarding that depended on it', () => {
    const state = sanitizeState({ ...valid, villageId: 'not-a-village' }, 'en', VILLAGES);
    expect(state.villageId).toBeNull();
    expect(state.onboarded).toBe(false);
  });

  it('rejects an unsupported language but keeps the rest', () => {
    const state = sanitizeState({ ...valid, language: 'fr' }, 'en', VILLAGES);
    expect(state.language).toBe('en');
    expect(state.villageId).toBe('sundarapuram');
  });

  it('drops malformed RSVPs, drafts and list entries', () => {
    const state = sanitizeState(
      {
        ...valid,
        reactions: ['ok', 7, null, 'x'.repeat(500)],
        rsvps: { e1: 'going', e2: 'maybe', e3: 5 },
        drafts: [
          draft('good'),
          { ...draft('bad-village'), villageId: 'nowhere' },
          { ...draft('bad-lang'), language: 'xx' },
          { ...draft('bad-category'), category: 'ads' },
          { ...draft('empty'), body: '   ' },
          { ...draft('long'), body: 'a'.repeat(MAX_DRAFT_LENGTH + 1) },
          'not an object',
        ],
      },
      'en',
      VILLAGES,
    );
    expect(state.reactions).toEqual(['ok']);
    expect(state.rsvps).toEqual({ e1: 'going' });
    expect(state.drafts.map((d) => d.id)).toEqual(['good']);
  });

  it('does not let prototype-pollution style keys in', () => {
    const raw = JSON.parse('{"version":1,"rsvps":{"__proto__":"going","e1":"going"}}');
    const state = sanitizeState(raw, 'en', VILLAGES);
    expect(Object.keys(state.rsvps)).toEqual(['e1']);
    expect(({} as Record<string, unknown>).going).toBeUndefined();
  });
});
