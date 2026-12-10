import AsyncStorage from '@react-native-async-storage/async-storage';

import type { DemoState } from './demoState';

export const STORAGE_KEY = 'villora.demo.v1';

/** Where demo state is kept. Replaceable in tests. Failures never throw into the UI. */
export interface DemoStorage {
  load(): Promise<unknown>;
  save(state: DemoState): Promise<void>;
  clear(): Promise<void>;
}

export const asyncDemoStorage: DemoStorage = {
  async load() {
    try {
      const text = await AsyncStorage.getItem(STORAGE_KEY);
      return text === null ? null : (JSON.parse(text) as unknown);
    } catch {
      return null;
    }
  },
  async save(state) {
    try {
      await AsyncStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    } catch {
      // Local demo preferences only: losing a write is acceptable and must not crash the app.
    }
  },
  async clear() {
    try {
      await AsyncStorage.removeItem(STORAGE_KEY);
    } catch {
      // See above.
    }
  },
};
