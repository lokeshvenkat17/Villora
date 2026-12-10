import { createContext, useContext, useMemo, type ReactNode } from 'react';

import { createDemoContentSource } from './demo';
import type { ContentSource } from './source';

const ContentContext = createContext<ContentSource | null>(null);

/**
 * Supplies the content source to the tree. Today that is always the demo source. Swapping in a real
 * source later is a change here, not in screens.
 */
export function ContentProvider({
  children,
  source,
}: {
  children: ReactNode;
  source?: ContentSource;
}) {
  const value = useMemo(() => source ?? createDemoContentSource(new Date()), [source]);
  return <ContentContext.Provider value={value}>{children}</ContentContext.Provider>;
}

export function useContent(): ContentSource {
  const source = useContext(ContentContext);
  if (!source) {
    throw new Error('useContent must be used inside <ContentProvider>.');
  }
  return source;
}
