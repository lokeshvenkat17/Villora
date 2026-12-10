import { useTranslation } from 'react-i18next';

import { EventCard } from '../../src/components/EventCard';
import { CardGrid, Screen } from '../../src/components/Layout';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';

export default function EventsScreen() {
  const { t } = useTranslation();
  const content = useContent();
  const village = useSelectedVillage();
  if (!village) return null;

  const events = content.events(village.id);
  return (
    <Screen>
      <PageHeader title={t('events.title')} back={{ fallback: '/home' }} />
      {events.length === 0 ? (
        <EmptyState icon="calendar-outline" message={t('events.empty')} />
      ) : (
        <CardGrid>
          {events.map((e) => (
            <EventCard key={e.id} event={e} />
          ))}
        </CardGrid>
      )}
    </Screen>
  );
}
