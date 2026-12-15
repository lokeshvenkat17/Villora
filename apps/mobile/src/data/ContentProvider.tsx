import { createContext, useContext, useMemo, type ReactNode } from 'react';
import { orderFeed, type ContentSource } from './source';

const ContentContext = createContext<ContentSource | null>(null);

/**
 * Community content for real villages. Until announcements, events, posts and the village directory have server
 * endpoints, every list is empty and each screen shows its empty state. Villages come from the geography API
 * (see useSelectedVillage), not from here.
 */
export function createConnectedContentSource(now: Date): ContentSource {
  return {
    kind: 'connected',
    now,
    villages: () => [],
    village: () => undefined,
    posts: () => [],
    announcements: () => [],
    announcement: () => undefined,
    events: () => [],
    event: () => undefined,
    directory: () => [],
    notifications: () => [],
    feed: () => orderFeed([], [], [], now),
  };
}

export function ContentProvider({
  children,
  source,
}: {
  children: ReactNode;
  source?: ContentSource;
}) {
  const value = useMemo(() => source ?? createConnectedContentSource(new Date()), [source]);
  return <ContentContext.Provider value={value}>{children}</ContentContext.Provider>;
}

export function useContent(): ContentSource {
  const value = useContext(ContentContext);
  if (!value) {
    throw new Error('useContent must be used inside <ContentProvider>.');
  }
  return value;
}
