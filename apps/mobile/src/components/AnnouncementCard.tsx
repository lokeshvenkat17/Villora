import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import type { Announcement } from '../data/types';
import { formatDate } from '../i18n/format';
import { useLang, useLocalizer } from '../i18n/useLang';
import { openAnnouncement } from '../navigation/links';
import { colors, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Card } from './Card';
import { announcementIcons } from './categoryIcons';
import { Fact } from './Sections';

export function AnnouncementBadges({ announcement }: { announcement: Announcement }) {
  const { t } = useTranslation();
  return (
    <View style={styles.badges}>
      {announcement.priority === 'important' ? (
        <Badge label={t('announcements.priority.important')} tone="important" icon="alert-circle" />
      ) : (
        <Badge label={t('announcements.priority.general')} tone="neutral" />
      )}
      <Badge
        label={t(`announcements.category.${announcement.category}`)}
        tone="info"
        icon={announcementIcons[announcement.category]}
      />
    </View>
  );
}

export function AnnouncementCard({ announcement }: { announcement: Announcement }) {
  const { t } = useTranslation();
  const router = useRouter();
  const lang = useLang();
  const localize = useLocalizer();
  const title = localize(announcement.title);
  const body = localize(announcement.body);
  const issuer = localize(announcement.issuer);

  return (
    <Card
      onPress={() => openAnnouncement(router, announcement.id)}
      label={t('a11y.viewDetails', { title: title.text })}
      stripe={announcement.priority === 'important' ? colors.accent : undefined}
    >
      <AnnouncementBadges announcement={announcement} />
      <AppText variant="heading" lang={title.lang}>
        {title.text}
      </AppText>
      <AppText numberOfLines={2} color={colors.textSecondary} lang={body.lang}>
        {body.text}
      </AppText>
      <View style={styles.meta}>
        <Fact icon="business-outline" text={issuer.text} lang={issuer.lang} />
        <Fact icon="calendar-outline" text={formatDate(announcement.publishedAt, lang)} />
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  badges: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  meta: { gap: spacing.xs, marginTop: spacing.xs },
});
