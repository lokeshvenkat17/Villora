import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import type { EventItem } from '../data/types';
import { formatDayMonth, formatTime } from '../i18n/format';
import { useLang, useLocalizer } from '../i18n/useLang';
import { openEvent } from '../navigation/links';
import { useDemo } from '../state/DemoStateProvider';
import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Card } from './Card';
import { Fact } from './Sections';

export function DateBlock({ iso }: { iso: string }) {
  const lang = useLang();
  const { day, month } = formatDayMonth(iso, lang);
  return (
    <View
      style={styles.dateBlock}
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
    >
      <AppText variant="title" color={colors.onPrimary} style={{ textAlign: 'center' }}>
        {day}
      </AppText>
      <AppText
        variant="caption"
        weight="600"
        color={colors.onPrimary}
        style={{ textAlign: 'center' }}
      >
        {month}
      </AppText>
    </View>
  );
}

/** Counts include the user's own simulated response, so the RSVP visibly changes the numbers. */
export function useRsvpCounts(event: EventItem) {
  const { state } = useDemo();
  const status = state.rsvps[event.id];
  return {
    status,
    going: event.goingCount + (status === 'going' ? 1 : 0),
    interested: event.interestedCount + (status === 'interested' ? 1 : 0),
  };
}

export function EventCard({ event }: { event: EventItem }) {
  const { t } = useTranslation();
  const router = useRouter();
  const lang = useLang();
  const localize = useLocalizer();
  const title = localize(event.title);
  const venue = localize(event.venue);
  const { status, going } = useRsvpCounts(event);

  return (
    <Card
      onPress={() => openEvent(router, event.id)}
      label={t('a11y.viewDetails', { title: title.text })}
    >
      <View style={styles.row}>
        <DateBlock iso={event.startsAt} />
        <View style={styles.body}>
          <AppText variant="heading" lang={title.lang}>
            {title.text}
          </AppText>
          <Fact icon="time-outline" text={formatTime(event.startsAt, lang)} />
          <Fact icon="location-outline" text={venue.text} lang={venue.lang} />
          <View style={styles.footer}>
            <AppText variant="caption" color={colors.textSecondary}>
              {t('events.goingCount', { n: going })}
            </AppText>
            {status ? (
              <Badge
                label={status === 'going' ? t('events.youAreGoing') : t('events.youAreInterested')}
                tone="success"
                icon="checkmark-circle"
              />
            ) : null}
          </View>
        </View>
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.lg },
  body: { flex: 1, gap: spacing.xs },
  footer: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: spacing.sm,
    marginTop: spacing.xs,
  },
  dateBlock: {
    width: 56,
    minHeight: 64,
    alignSelf: 'flex-start',
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.md,
    backgroundColor: colors.primary,
    paddingVertical: spacing.sm,
  },
});
