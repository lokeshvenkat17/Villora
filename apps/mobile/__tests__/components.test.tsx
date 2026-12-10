import { act, fireEvent, render, screen } from '@testing-library/react-native';
import type { ReactNode } from 'react';

import { createDemoContentSource } from '../src/data/demo';
import { ContentProvider } from '../src/data/ContentProvider';
import { LanguageSwitcher } from '../src/components/LanguageSwitcher';
import { PostCard } from '../src/components/PostCard';
import { RsvpPanel } from '../src/components/RsvpPanel';
import i18n from '../src/i18n';
import { DemoStateProvider, useDemo } from '../src/state/DemoStateProvider';
import type { DemoStorage } from '../src/state/storage';

const source = createDemoContentSource(new Date('2026-11-23T10:00:00Z'));

function memoryStorage(initial: unknown = null): DemoStorage & { saved: unknown[] } {
  const saved: unknown[] = [];
  return {
    saved,
    load: async () => initial,
    save: async (state) => {
      saved.push(state);
    },
    clear: async () => {},
  };
}

function Providers({ children, storage }: { children: ReactNode; storage: DemoStorage }) {
  return (
    <ContentProvider source={source}>
      <DemoStateProvider storage={storage}>{children}</DemoStateProvider>
    </ContentProvider>
  );
}

/** Renders children once stored state has loaded, as the real app does. */
function Ready({ children }: { children: ReactNode }) {
  const { ready } = useDemo();
  return ready ? <>{children}</> : null;
}

async function mount(ui: ReactNode, storage = memoryStorage()) {
  const view = await render(
    <Providers storage={storage}>
      <Ready>{ui}</Ready>
    </Providers>,
  );
  return { view, storage };
}

afterEach(async () => {
  await act(async () => {
    await i18n.changeLanguage('en');
  });
});

describe('LanguageSwitcher', () => {
  it('switches the interface to Telugu and back, and persists the choice', async () => {
    const { storage } = await mount(<LanguageSwitcher />);
    const telugu = await screen.findByRole('radio', { name: 'తెలుగు' });
    await fireEvent.press(telugu);

    expect(i18n.language).toBe('te');
    expect(i18n.t('nav.home')).toBe('హోమ్');
    expect((storage.saved.at(-1) as { language: string }).language).toBe('te');

    await fireEvent.press(await screen.findByRole('radio', { name: 'English' }));
    expect(i18n.language).toBe('en');
  });

  it('exposes which language is selected', async () => {
    await mount(<LanguageSwitcher />);
    const english = await screen.findByRole('radio', { name: 'English' });
    expect(english).toBeSelected();
  });
});

describe('RsvpPanel', () => {
  const event = source.event('evt-c1')!;

  it('adds the simulated response to the count and says it is stored on the device only', async () => {
    const { storage } = await mount(<RsvpPanel event={event} />);
    expect(await screen.findByText(/48 going/)).toBeOnTheScreen();

    await fireEvent.press(screen.getByRole('button', { name: "I'm going" }));

    expect(await screen.findByText(/49 going/)).toBeOnTheScreen();
    expect(screen.getAllByText('You are going').length).toBeGreaterThan(0);
    expect(screen.getByText(/stored on this device only/)).toBeOnTheScreen();
    expect(screen.getByText(/reminders are not available/)).toBeOnTheScreen();
    expect((storage.saved.at(-1) as { rsvps: Record<string, string> }).rsvps).toEqual({
      'evt-c1': 'going',
    });
  });

  it('moves between Going and Interested and can remove the response', async () => {
    await mount(<RsvpPanel event={event} />);
    await fireEvent.press(await screen.findByRole('button', { name: "I'm going" }));
    await fireEvent.press(screen.getByRole('button', { name: 'Interested' }));

    expect(await screen.findByText(/48 going · 13 interested/)).toBeOnTheScreen();

    await fireEvent.press(screen.getByRole('button', { name: 'Remove my response' }));
    expect(await screen.findByText(/48 going · 12 interested/)).toBeOnTheScreen();
  });
});

describe('PostCard', () => {
  const telugu = source.posts('chintalapadu').find((p) => p.language === 'te')!;

  it('shows the post in its own language even when the interface is English, and toggles Helpful', async () => {
    await mount(<PostCard post={telugu} />);

    expect(await screen.findByText(telugu.body)).toBeOnTheScreen();

    const before = telugu.helpfulCount;
    await fireEvent.press(screen.getByRole('button', { name: `Helpful · ${before}` }));
    expect(
      await screen.findByRole('button', { name: `Helpful · ${before + 1}` }),
    ).toBeOnTheScreen();

    await fireEvent.press(screen.getByRole('button', { name: `Helpful · ${before + 1}` }));
    expect(await screen.findByRole('button', { name: `Helpful · ${before}` })).toBeOnTheScreen();
  });
});
