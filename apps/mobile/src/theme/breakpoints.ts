import { useWindowDimensions } from 'react-native';

export type Breakpoint = 'compact' | 'medium' | 'wide';

export const BREAKPOINTS = { medium: 640, wide: 1024 } as const;

export function breakpointFor(width: number): Breakpoint {
  if (width >= BREAKPOINTS.wide) return 'wide';
  if (width >= BREAKPOINTS.medium) return 'medium';
  return 'compact';
}

/** Maximum width of the main content column per breakpoint. */
export function contentMaxWidth(bp: Breakpoint): number {
  if (bp === 'wide') return 1120;
  if (bp === 'medium') return 720;
  return 720;
}

export function useBreakpoint(): Breakpoint {
  const { width } = useWindowDimensions();
  return breakpointFor(width);
}
