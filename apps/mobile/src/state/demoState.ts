import { POST_CATEGORIES, type PostCategory } from '../data/types';
import { isLang, type Lang } from '../i18n/languages';

/**
 * All demo interaction state. It lives on the device only and never reaches a server: reactions, event
 * responses and drafts here are SIMULATED. The reducer is pure so it can be tested without React.
 */

// 2: village IDs are real API UUIDs; version-1 state held fictional slugs and is discarded.
export const STATE_VERSION = 2;
export const MAX_DRAFTS = 20;
export const MAX_DRAFT_LENGTH = 2000;
const MAX_ENTRIES = 500;
const MAX_ID_LENGTH = 64;

export type RsvpStatus = 'going' | 'interested';

export type Draft = {
  id: string;
  villageId: string;
  category: PostCategory;
  language: Lang;
  body: string;
  createdAt: string;
};

export type DemoState = {
  version: typeof STATE_VERSION;
  language: Lang;
  onboarded: boolean;
  villageId: string | null;
  reactions: string[];
  rsvps: Record<string, RsvpStatus>;
  readNotifications: string[];
  drafts: Draft[];
};

export type DemoAction =
  | { type: 'hydrate'; state: DemoState }
  | { type: 'setLanguage'; language: Lang }
  | { type: 'completeOnboarding'; villageId: string }
  | { type: 'selectVillage'; villageId: string }
  | { type: 'toggleReaction'; postId: string }
  | { type: 'setRsvp'; eventId: string; status: RsvpStatus | null }
  | { type: 'markRead'; ids: string[] }
  | { type: 'saveDraft'; draft: Draft }
  | { type: 'deleteDraft'; id: string }
  | { type: 'reset'; language: Lang };

export function initialState(language: Lang): DemoState {
  return {
    version: STATE_VERSION,
    language,
    onboarded: false,
    villageId: null,
    reactions: [],
    rsvps: {},
    readNotifications: [],
    drafts: [],
  };
}

export function reducer(state: DemoState, action: DemoAction): DemoState {
  switch (action.type) {
    case 'hydrate':
      return action.state;
    case 'setLanguage':
      return { ...state, language: action.language };
    case 'completeOnboarding':
      return { ...state, onboarded: true, villageId: action.villageId };
    case 'selectVillage':
      return { ...state, villageId: action.villageId };
    case 'toggleReaction': {
      const has = state.reactions.includes(action.postId);
      return {
        ...state,
        reactions: has
          ? state.reactions.filter((id) => id !== action.postId)
          : [...state.reactions, action.postId].slice(-MAX_ENTRIES),
      };
    }
    case 'setRsvp': {
      const rsvps = { ...state.rsvps };
      if (action.status === null) {
        delete rsvps[action.eventId];
      } else {
        rsvps[action.eventId] = action.status;
      }
      return { ...state, rsvps };
    }
    case 'markRead':
      return {
        ...state,
        readNotifications: [...new Set([...state.readNotifications, ...action.ids])].slice(
          -MAX_ENTRIES,
        ),
      };
    case 'saveDraft': {
      const body = action.draft.body.trim();
      if (body.length === 0 || body.length > MAX_DRAFT_LENGTH) {
        return state;
      }
      return {
        ...state,
        drafts: [{ ...action.draft, body }, ...state.drafts].slice(0, MAX_DRAFTS),
      };
    }
    case 'deleteDraft':
      return { ...state, drafts: state.drafts.filter((d) => d.id !== action.id) };
    case 'reset':
      return initialState(action.language);
  }
}

// --- Persistence safety -------------------------------------------------------------------------

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function safeId(value: unknown): value is string {
  return typeof value === 'string' && value.length > 0 && value.length <= MAX_ID_LENGTH;
}

function stringList(value: unknown): string[] {
  return Array.isArray(value) ? value.filter(safeId).slice(-MAX_ENTRIES) : [];
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** A village ID from the API. Whether it is still published is checked when it is loaded. */
export function isVillageId(value: unknown): value is string {
  return typeof value === 'string' && UUID.test(value);
}

function sanitizeDraft(value: unknown): Draft | null {
  if (!isRecord(value)) return null;
  const { id, villageId, category, language, body, createdAt } = value;
  if (
    !safeId(id) ||
    !isVillageId(villageId) ||
    typeof body !== 'string' ||
    typeof createdAt !== 'string' ||
    !isLang(language) ||
    !(POST_CATEGORIES as readonly unknown[]).includes(category)
  ) {
    return null;
  }
  const trimmed = body.trim();
  if (trimmed.length === 0 || trimmed.length > MAX_DRAFT_LENGTH) return null;
  return {
    id,
    villageId,
    category: category as PostCategory,
    language,
    body: trimmed,
    createdAt: Number.isNaN(Date.parse(createdAt)) ? new Date(0).toISOString() : createdAt,
  };
}

/**
 * Stored data is untrusted (another version, a corrupted file, a hand-edited browser store). Anything
 * unexpected is dropped, never repaired by guessing, and malformed village IDs are discarded.
 */
export function sanitizeState(raw: unknown, fallbackLanguage: Lang): DemoState {
  const base = initialState(fallbackLanguage);
  if (!isRecord(raw) || raw.version !== STATE_VERSION) return base;

  const villageId = isVillageId(raw.villageId) ? raw.villageId : null;

  const rsvps: Record<string, RsvpStatus> = {};
  if (isRecord(raw.rsvps)) {
    for (const [eventId, status] of Object.entries(raw.rsvps).slice(0, MAX_ENTRIES)) {
      if (safeId(eventId) && (status === 'going' || status === 'interested')) {
        rsvps[eventId] = status;
      }
    }
  }

  const drafts = Array.isArray(raw.drafts)
    ? raw.drafts
        .map((d) => sanitizeDraft(d))
        .filter((d): d is Draft => d !== null)
        .slice(0, MAX_DRAFTS)
    : [];

  return {
    version: STATE_VERSION,
    language: isLang(raw.language) ? raw.language : fallbackLanguage,
    // Onboarding only counts if a valid village survived; otherwise start again.
    onboarded: raw.onboarded === true && villageId !== null,
    villageId,
    reactions: stringList(raw.reactions),
    rsvps,
    readNotifications: stringList(raw.readNotifications),
    drafts,
  };
}

export function isDraftBodyValid(body: string): 'ok' | 'empty' | 'tooLong' {
  const length = body.trim().length;
  if (length === 0) return 'empty';
  if (length > MAX_DRAFT_LENGTH) return 'tooLong';
  return 'ok';
}
