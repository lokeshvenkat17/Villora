import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import type { EventItem } from '../data/types';
import { useDemo } from '../state/DemoStateProvider';
import { colors, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Button } from './Button';
import { Card } from './Card';
import { useRsvpCounts } from './EventCard';
import { Icon } from './Icon';
import { Touchable } from './Touchable';

/**
 * Going / Interested response for an event. SIMULATED: the choice is stored on this device and the
 * organizer is never told. The card says so, and says reminders are unavailable (they are deferred).
 */
export function RsvpPanel({ event }: { event: EventItem }) {
  const { t } = useTranslation();
  const { actions } = useDemo();
  const { status, going, interested } = useRsvpCounts(event);

  return (
    <Card>
      <AppText variant="heading" accessibilityRole="header">
        {t('events.rsvpPrompt')}
      </AppText>
      <View style={styles.buttons}>
        <Button
          label={t('events.going')}
          icon={status === 'going' ? 'checkmark-circle' : 'checkmark-circle-outline'}
          variant={status === 'going' ? 'primary' : 'secondary'}
          selected={status === 'going'}
          onPress={() => actions.setRsvp(event.id, status === 'going' ? null : 'going')}
        />
        <Button
          label={t('events.interested')}
          icon={status === 'interested' ? 'star' : 'star-outline'}
          variant={status === 'interested' ? 'primary' : 'secondary'}
          selected={status === 'interested'}
          onPress={() => actions.setRsvp(event.id, status === 'interested' ? null : 'interested')}
        />
      </View>

      <View accessibilityLiveRegion="polite" style={{ gap: spacing.xs }}>
        <AppText variant="label" color={colors.textSecondary}>
          {`${t('events.goingCount', { n: going })} · ${t('events.interestedCount', { n: interested })}`}
        </AppText>
        {status ? (
          <AppText variant="label" weight="600" color={colors.primary}>
            {status === 'going' ? t('events.youAreGoing') : t('events.youAreInterested')}
          </AppText>
        ) : null}
      </View>

      {status ? (
        <Touchable onPress={() => actions.setRsvp(event.id, null)} label={t('events.clearRsvp')}>
          <View style={styles.clear}>
            <AppText variant="label" weight="600" color={colors.primary}>
              {t('events.clearRsvp')}
            </AppText>
          </View>
        </Touchable>
      ) : null}

      <View style={styles.note}>
        <Icon name="information-circle-outline" size={16} color={colors.accentText} />
        <AppText variant="caption" color={colors.accentText} style={{ flexShrink: 1 }}>
          {t('events.rsvpSimulated')}
        </AppText>
      </View>
      <View style={styles.note}>
        <Icon name="notifications-off-outline" size={16} color={colors.textSecondary} />
        <AppText variant="caption" color={colors.textSecondary} style={{ flexShrink: 1 }}>
          {t('events.remindersUnavailable')}
        </AppText>
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  buttons: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  clear: { minHeight: 44, justifyContent: 'center' },
  note: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
