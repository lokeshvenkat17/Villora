import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import type { DirectoryEntry } from '../data/types';
import { formatDate } from '../i18n/format';
import { useLang, useLocalizer } from '../i18n/useLang';
import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Card } from './Card';
import { directoryIcons } from './categoryIcons';
import { Icon } from './Icon';
import { Fact } from './Sections';

/** Public information with its source and review date visible (freshness is part of trust). */
export function DirectoryCard({ entry }: { entry: DirectoryEntry }) {
  const { t } = useTranslation();
  const lang = useLang();
  const localize = useLocalizer();
  const name = localize(entry.name);
  const where = localize(entry.where);
  const hours = localize(entry.hours);
  const services = localize(entry.services);

  return (
    <Card>
      <View style={styles.head}>
        <View
          style={styles.icon}
          accessibilityElementsHidden
          importantForAccessibility="no-hide-descendants"
        >
          <Icon name={directoryIcons[entry.category]} size={22} color={colors.primary} />
        </View>
        <View style={{ flex: 1, gap: spacing.xs }}>
          <Badge label={t(`directory.category.${entry.category}`)} />
          <AppText variant="heading" lang={name.lang}>
            {name.text}
          </AppText>
        </View>
      </View>
      <Fact icon="location-outline" text={where.text} lang={where.lang} />
      <Fact icon="time-outline" text={hours.text} lang={hours.lang} />
      <Fact icon="list-outline" text={services.text} lang={services.lang} />
      <View style={styles.source}>
        <Badge label={t('demo.sampleSource')} tone="demo" />
        <AppText variant="caption" color={colors.textSecondary}>
          {t('directory.lastReviewed', { date: formatDate(entry.lastReviewedAt, lang) })}
        </AppText>
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  head: { flexDirection: 'row', gap: spacing.md, alignItems: 'flex-start' },
  icon: {
    width: 44,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.md,
    backgroundColor: colors.primarySoft,
  },
  source: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: spacing.sm,
    marginTop: spacing.xs,
  },
});
