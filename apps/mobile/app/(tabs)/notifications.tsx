import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AppText } from '../../src/components/AppText';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Icon } from '../../src/components/Icon';
import { Screen } from '../../src/components/Layout';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import type { NotificationItem } from '../../src/data/types';
import { formatDate } from '../../src/i18n/format';
import { useLang, useLocalizer } from '../../src/i18n/useLang';
import { openAnnouncement, openEvent } from '../../src/navigation/links';
import { useDemo } from '../../src/state/DemoStateProvider';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, spacing } from '../../src/theme/tokens';

/**
 * In-app inbox generated from the sample content. Read state is local. There is no push: the card at the
 * bottom says so, because push delivery is deferred for the zero-cost preview.
 */
export default function NotificationsScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const lang = useLang();
  const localize = useLocalizer();
  const content = useContent();
  const village = useSelectedVillage();
  const { state, actions } = useDemo();
  if (!village) return null;

  const items = content.notifications(village.id);
  const unreadIds = items.filter((n) => !state.readNotifications.includes(n.id)).map((n) => n.id);

  const describe = (n: NotificationItem): string => {
    if (n.kind === 'announcement') {
      const a = content.announcement(n.refId);
      return a ? t('notifications.newAnnouncement', { title: localize(a.title).text }) : '';
    }
    const e = content.event(n.refId);
    return e ? t('notifications.upcomingEvent', { title: localize(e.title).text }) : '';
  };

  const open = (n: NotificationItem) => {
    actions.markRead([n.id]);
    if (n.kind === 'announcement') openAnnouncement(router, n.refId);
    else openEvent(router, n.refId);
  };

  return (
    <Screen>
      <PageHeader title={t('notifications.title')} />
      {unreadIds.length > 0 ? (
        <Button
          label={t('notifications.markAllRead')}
          variant="secondary"
          icon="checkmark-done"
          onPress={() => actions.markRead(unreadIds)}
        />
      ) : null}

      {items.length === 0 ? (
        <EmptyState icon="notifications-outline" message={t('notifications.empty')} />
      ) : (
        <View style={{ gap: spacing.md }}>
          {items.map((n) => {
            const unread = !state.readNotifications.includes(n.id);
            const text = describe(n);
            const label = unread ? `${t('a11y.unreadNotification')}. ${text}` : text;
            return (
              <Card
                key={n.id}
                onPress={() => open(n)}
                label={label}
                stripe={unread ? colors.primary : undefined}
              >
                <View style={styles.row}>
                  <Icon
                    name={n.kind === 'announcement' ? 'megaphone' : 'calendar'}
                    size={22}
                    color={colors.primary}
                  />
                  <View style={{ flex: 1, gap: 2 }}>
                    <AppText weight={unread ? '600' : '400'}>{text}</AppText>
                    <AppText variant="caption" color={colors.textSecondary}>
                      {formatDate(n.at, lang)}
                    </AppText>
                  </View>
                  {unread ? <View style={styles.dot} /> : null}
                </View>
              </Card>
            );
          })}
        </View>
      )}

      <View style={styles.note}>
        <Icon name="notifications-off-outline" size={16} color={colors.textSecondary} />
        <AppText variant="caption" color={colors.textSecondary} style={{ flexShrink: 1 }}>
          {t('notifications.pushNote')}
        </AppText>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  dot: { width: 10, height: 10, borderRadius: 5, backgroundColor: colors.accent },
  note: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
