import { useLocalSearchParams } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AnnouncementBadges } from '../../../src/components/AnnouncementCard';
import { AppText } from '../../../src/components/AppText';
import { Badge } from '../../../src/components/Badge';
import { Card } from '../../../src/components/Card';
import { Icon } from '../../../src/components/Icon';
import { Screen } from '../../../src/components/Layout';
import { EmptyState, Fact, PageHeader } from '../../../src/components/Sections';
import { useContent } from '../../../src/data/ContentProvider';
import { formatDate } from '../../../src/i18n/format';
import { useLang, useLocalizer } from '../../../src/i18n/useLang';
import { colors, spacing } from '../../../src/theme/tokens';

export default function AnnouncementDetailScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id: string }>();
  const content = useContent();
  const lang = useLang();
  const localize = useLocalizer();
  const announcement = id ? content.announcement(id) : undefined;

  if (!announcement) {
    return (
      <Screen>
        <PageHeader title={t('announcements.title')} back={{ fallback: '/announcements' }} />
        <EmptyState message={t('announcements.empty')} />
      </Screen>
    );
  }

  const title = localize(announcement.title);
  const body = localize(announcement.body);
  const issuer = localize(announcement.issuer);
  const fallbackLanguage = [title, body].find((p) => p.isFallback);

  return (
    <Screen>
      <PageHeader title={t('announcements.title')} back={{ fallback: '/announcements' }} />

      <Card stripe={announcement.priority === 'important' ? colors.accent : undefined}>
        <AnnouncementBadges announcement={announcement} />
        <AppText variant="title" accessibilityRole="header" lang={title.lang}>
          {title.text}
        </AppText>

        <View style={styles.facts}>
          <Fact
            icon="business-outline"
            text={t('announcements.issuedBy', { name: issuer.text })}
            lang={issuer.lang}
          />
          <Fact
            icon="calendar-outline"
            text={t('announcements.published', {
              date: formatDate(announcement.publishedAt, lang),
            })}
          />
          {announcement.validUntil ? (
            <Fact
              icon="hourglass-outline"
              text={t('announcements.validUntil', {
                date: formatDate(announcement.validUntil, lang),
              })}
            />
          ) : null}
        </View>
        <Badge label={t('demo.demoOrg')} tone="demo" icon="flask" />

        <AppText lang={body.lang}>{body.text}</AppText>

        {fallbackLanguage ? (
          <View style={styles.fallback}>
            <Icon name="language" size={16} color={colors.infoText} />
            <AppText variant="caption" color={colors.infoText} style={{ flexShrink: 1 }}>
              {t('announcements.languageFallback', {
                language: t(`languages.${fallbackLanguage.lang}`),
              })}
            </AppText>
          </View>
        ) : null}
      </Card>

      {announcement.correction ? (
        <Card>
          <AppText variant="heading" accessibilityRole="header">
            {t('announcements.correctionHistory')}
          </AppText>
          <View style={styles.history}>
            <Icon name="create-outline" size={18} color={colors.accentText} />
            <View style={{ flex: 1, gap: 2 }}>
              <AppText variant="label" weight="600">
                {t('announcements.corrected', {
                  date: formatDate(announcement.correction.correctedAt, lang),
                })}
              </AppText>
              <AppText variant="label" color={colors.textSecondary}>
                {t('announcements.correctionReason', {
                  reason: localize(announcement.correction.reason).text,
                })}
              </AppText>
            </View>
          </View>
          <View style={styles.history}>
            <Icon name="document-text-outline" size={18} color={colors.textSecondary} />
            <AppText variant="label" color={colors.textSecondary} style={{ flex: 1 }}>
              {t('announcements.originalPublished', {
                date: formatDate(announcement.publishedAt, lang),
              })}
            </AppText>
          </View>
        </Card>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  facts: { gap: spacing.xs },
  fallback: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: spacing.sm,
    padding: spacing.md,
    borderRadius: 12,
    backgroundColor: colors.infoSoft,
  },
  history: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
