import {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useReducer,
  useState,
  type ReactNode,
} from 'react';
import { Platform } from 'react-native';

import { useContent } from '../data/ContentProvider';
import type { PostCategory } from '../data/types';
import i18n from '../i18n';
import { detectDeviceLanguage, type Lang } from '../i18n/languages';
import {
  initialState,
  reducer,
  sanitizeState,
  type DemoState,
  type Draft,
  type RsvpStatus,
} from './demoState';
import { asyncDemoStorage, type DemoStorage } from './storage';

export type DemoActions = {
  setLanguage(language: Lang): void;
  completeOnboarding(villageId: string): void;
  selectVillage(villageId: string): void;
  toggleReaction(postId: string): void;
  setRsvp(eventId: string, status: RsvpStatus | null): void;
  markRead(ids: string[]): void;
  saveDraft(input: {
    villageId: string;
    category: PostCategory;
    language: Lang;
    body: string;
  }): void;
  deleteDraft(id: string): void;
  resetDemo(): Promise<void>;
};

type DemoContextValue = { state: DemoState; ready: boolean; actions: DemoActions };

const DemoContext = createContext<DemoContextValue | null>(null);

/** Local ID for a draft. It never becomes a server ID (api-contract.md, offline semantics). */
function newLocalId(): string {
  return `d-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`;
}

export function DemoStateProvider({
  children,
  storage = asyncDemoStorage,
}: {
  children: ReactNode;
  storage?: DemoStorage;
}) {
  const content = useContent();
  const [state, dispatch] = useReducer(reducer, undefined, () =>
    initialState(detectDeviceLanguage()),
  );
  const [ready, setReady] = useState(false);

  // Load once. The stored value is validated, never trusted.
  useEffect(() => {
    let cancelled = false;
    void storage.load().then((raw) => {
      if (cancelled) return;
      const villageIds = content.villages().map((v) => v.id);
      dispatch({ type: 'hydrate', state: sanitizeState(raw, detectDeviceLanguage(), villageIds) });
      setReady(true);
    });
    return () => {
      cancelled = true;
    };
  }, [storage, content]);

  useEffect(() => {
    if (ready) void storage.save(state);
  }, [ready, state, storage]);

  // Keep i18n and the web document language in step with the chosen language.
  useEffect(() => {
    if (i18n.language !== state.language) {
      void i18n.changeLanguage(state.language);
    }
    if (Platform.OS === 'web' && typeof document !== 'undefined') {
      document.documentElement.lang = state.language;
    }
  }, [state.language]);

  const actions = useMemo<DemoActions>(
    () => ({
      setLanguage: (language) => dispatch({ type: 'setLanguage', language }),
      completeOnboarding: (villageId) => dispatch({ type: 'completeOnboarding', villageId }),
      selectVillage: (villageId) => dispatch({ type: 'selectVillage', villageId }),
      toggleReaction: (postId) => dispatch({ type: 'toggleReaction', postId }),
      setRsvp: (eventId, status) => dispatch({ type: 'setRsvp', eventId, status }),
      markRead: (ids) => dispatch({ type: 'markRead', ids }),
      saveDraft: ({ villageId, category, language, body }) => {
        dispatch({
          type: 'saveDraft',
          draft: {
            id: newLocalId(),
            villageId,
            category,
            language,
            body,
            createdAt: new Date().toISOString(),
          } satisfies Draft,
        });
      },
      deleteDraft: (id) => dispatch({ type: 'deleteDraft', id }),
      resetDemo: async () => {
        await storage.clear();
        dispatch({ type: 'reset', language: detectDeviceLanguage() });
      },
    }),
    [storage],
  );

  const value = useMemo(() => ({ state, ready, actions }), [state, ready, actions]);
  return <DemoContext.Provider value={value}>{children}</DemoContext.Provider>;
}

export function useDemo(): DemoContextValue {
  const value = useContext(DemoContext);
  if (!value) {
    throw new Error('useDemo must be used inside <DemoStateProvider>.');
  }
  return value;
}
