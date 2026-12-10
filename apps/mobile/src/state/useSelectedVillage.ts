import { useContent } from '../data/ContentProvider';
import type { Village } from '../data/types';
import { useDemo } from './DemoStateProvider';

/**
 * The village the user chose to look at. This is a display preference only: it selects which sample
 * content to show and grants nothing (selected village is never authority).
 */
export function useSelectedVillage(): Village | undefined {
  const { state } = useDemo();
  const content = useContent();
  return state.villageId ? content.village(state.villageId) : undefined;
}
