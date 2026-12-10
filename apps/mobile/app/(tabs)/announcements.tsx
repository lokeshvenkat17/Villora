import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { AnnouncementCard } from '../../src/components/AnnouncementCard';
import { Chip } from '../../src/components/Chip';
import { CardGrid, Row, Screen } from '../../src/components/Layout';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import { isActive } from '../../src/data/source';
import { ANNOUNCEMENT_CATEGORIES, type AnnouncementCategory } from '../../src/data/types';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';

type CategoryFilter = 'all' | AnnouncementCategory;

export default function AnnouncementsScreen() {
  const { t } = useTranslation();
  const content = useContent();
  const village = useSelectedVillage();
  const [category, setCategory] = useState<CategoryFilter>('all');
  const [importantOnly, setImportantOnly] = useState(false);
  if (!village) return null;

  const items = content
    .announcements(village.id)
    .filter((a) => isActive(a, content.now))
    .filter((a) => category === 'all' || a.category === category)
    .filter((a) => !importantOnly || a.priority === 'important');

  return (
    <Screen>
      <PageHeader title={t('announcements.title')} back={{ fallback: '/home' }} />

      <View style={{ gap: 12 }}>
        <View accessibilityRole="radiogroup" accessibilityLabel={t('announcements.filterCategory')}>
          <Row>
            <Chip
              label={t('announcements.all')}
              selected={category === 'all'}
              onPress={() => setCategory('all')}
            />
            {ANNOUNCEMENT_CATEGORIES.map((c) => (
              <Chip
                key={c}
                label={t(`announcements.category.${c}`)}
                selected={category === c}
                onPress={() => setCategory(c)}
              />
            ))}
          </Row>
        </View>
        <Row>
          <Chip
            kind="checkbox"
            label={t('announcements.importantOnly')}
            selected={importantOnly}
            onPress={() => setImportantOnly((v) => !v)}
          />
        </Row>
      </View>

      {items.length === 0 ? (
        <EmptyState message={t('announcements.empty')} />
      ) : (
        <CardGrid>
          {items.map((a) => (
            <AnnouncementCard key={a.id} announcement={a} />
          ))}
        </CardGrid>
      )}
    </Screen>
  );
}
