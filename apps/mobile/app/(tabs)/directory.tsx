import { useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { AppText } from '../../src/components/AppText';
import { Chip } from '../../src/components/Chip';
import { DirectoryCard } from '../../src/components/DirectoryCard';
import { CardGrid, Row, Screen } from '../../src/components/Layout';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import { DIRECTORY_CATEGORIES, type DirectoryCategory } from '../../src/data/types';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors } from '../../src/theme/tokens';

type CategoryFilter = 'all' | DirectoryCategory;

function initialFilter(param: string | undefined): CategoryFilter {
  return (DIRECTORY_CATEGORIES as readonly string[]).includes(param ?? '')
    ? (param as DirectoryCategory)
    : 'all';
}

/** Public village information with source and last-reviewed date on every entry. */
export default function DirectoryScreen() {
  const { t } = useTranslation();
  const { category: categoryParam } = useLocalSearchParams<{ category?: string }>();
  const content = useContent();
  const village = useSelectedVillage();
  // Tab screens stay mounted, so a new `category` route parameter must win over an older chip choice.
  // The choice remembers which parameter it was made under; a different parameter resets to it.
  const [choice, setChoice] = useState<{ param: string | undefined; value: CategoryFilter }>({
    param: categoryParam,
    value: initialFilter(categoryParam),
  });
  const category = choice.param === categoryParam ? choice.value : initialFilter(categoryParam);
  const setCategory = (value: CategoryFilter) => setChoice({ param: categoryParam, value });

  if (!village) return null;

  const entries = content
    .directory(village.id)
    .filter((e) => category === 'all' || e.category === category);

  return (
    <Screen>
      <PageHeader title={t('directory.title')} back={{ fallback: '/home' }} />
      <AppText color={colors.textSecondary}>{t('directory.subtitle')}</AppText>

      <View accessibilityRole="radiogroup" accessibilityLabel={t('directory.filterLabel')}>
        <Row>
          <Chip
            label={t('directory.all')}
            selected={category === 'all'}
            onPress={() => setCategory('all')}
          />
          {DIRECTORY_CATEGORIES.map((c) => (
            <Chip
              key={c}
              label={t(`directory.category.${c}`)}
              selected={category === c}
              onPress={() => setCategory(c)}
            />
          ))}
        </Row>
      </View>

      {entries.length === 0 ? (
        <EmptyState message={t('community.empty')} />
      ) : (
        <CardGrid>
          {entries.map((e) => (
            <DirectoryCard key={e.id} entry={e} />
          ))}
        </CardGrid>
      )}
      <AppText variant="caption" color={colors.textSecondary}>
        {t('directory.noContact')}
      </AppText>
    </Screen>
  );
}
