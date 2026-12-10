import { useLocalSearchParams } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AppText } from '../../../src/components/AppText';
import { Badge } from '../../../src/components/Badge';
import { Card } from '../../../src/components/Card';
import { DateBlock } from '../../../src/components/EventCard';
import { Screen, TwoColumn } from '../../../src/components/Layout';
import { RsvpPanel } from '../../../src/components/RsvpPanel';
import { EmptyState, Fact, PageHeader } from '../../../src/components/Sections';
import { useContent } from '../../../src/data/ContentProvider';
import { formatDateWithWeekday, formatTime } from '../../../src/i18n/format';
import { useLang, useLocalizer } from '../../../src/i18n/useLang';
import { colors, spacing } from '../../../src/theme/tokens';

export default function EventDetailScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id: string }>();
  const content = useContent();
  const lang = useLang();
  const localize = useLocalizer();
  const event = id ? content.event(id) : undefined;

  if (!event) {
    return (
      <Screen>
        <PageHeader title={t('events.title')} back={{ fallback: '/events' }} />
        <EmptyState icon="calendar-outline" message={t('events.empty')} />
      </Screen>
    );
  }

  const title = localize(event.title);
  const description = localize(event.description);
  const venue = localize(event.venue);
  const organizer = localize(event.organizer);
  const access = event.accessibilityNote ? localize(event.accessibilityNote) : undefined;

  const details = (
    <Card>
      <View style={styles.titleRow}>
        <DateBlock iso={event.startsAt} />
        <AppText variant="title" accessibilityRole="header" lang={title.lang} style={{ flex: 1 }}>
          {title.text}
        </AppText>
      </View>

      <View style={styles.facts}>
        <Fact icon="calendar-outline" text={formatDateWithWeekday(event.startsAt, lang)} />
        <Fact
          icon="time-outline"
          text={`${formatTime(event.startsAt, lang)} · ${t('events.endsAt', { time: formatTime(event.endsAt, lang) })}`}
        />
        <Fact icon="location-outline" text={venue.text} lang={venue.lang} />
        <Fact
          icon="people-outline"
          text={t('events.organizer', { name: organizer.text })}
          lang={organizer.lang}
        />
      </View>
      <Badge label={t('demo.demoOrg')} tone="demo" icon="flask" />

      <AppText lang={description.lang}>{description.text}</AppText>

      {access ? (
        <View style={styles.access}>
          <AppText variant="label" weight="600" color={colors.infoText}>
            {t('events.accessibility')}
          </AppText>
          <AppText variant="label" color={colors.infoText} lang={access.lang}>
            {access.text}
          </AppText>
        </View>
      ) : null}
    </Card>
  );

  return (
    <Screen>
      <PageHeader title={t('events.title')} back={{ fallback: '/events' }} />
      <TwoColumn main={details} side={<RsvpPanel event={event} />} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  titleRow: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.lg },
  facts: { gap: spacing.xs },
  access: { gap: 2, padding: spacing.md, borderRadius: 12, backgroundColor: colors.infoSoft },
});
