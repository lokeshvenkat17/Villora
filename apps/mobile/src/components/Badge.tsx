import { StyleSheet, View } from 'react-native';

import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Icon, type IconName } from './Icon';

export type BadgeTone = 'important' | 'neutral' | 'info' | 'demo' | 'success';

const tones: Record<BadgeTone, { bg: string; fg: string }> = {
  important: { bg: colors.accentSoft, fg: colors.accentText },
  demo: { bg: colors.accentSoft, fg: colors.accentText },
  neutral: { bg: colors.primarySoft, fg: colors.primary },
  info: { bg: colors.infoSoft, fg: colors.infoText },
  success: { bg: colors.primarySoft, fg: colors.primary },
};

type Props = { label: string; tone?: BadgeTone; icon?: IconName };

/** A small status label. Meaning is always in the text (and usually an icon), never color alone. */
export function Badge({ label, tone = 'neutral', icon }: Props) {
  const t = tones[tone];
  return (
    <View style={[styles.badge, { backgroundColor: t.bg }]}>
      {icon ? <Icon name={icon} size={14} color={t.fg} /> : null}
      <AppText variant="caption" weight="600" color={t.fg}>
        {label}
      </AppText>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: {
    flexDirection: 'row',
    alignItems: 'center',
    alignSelf: 'flex-start',
    gap: 4,
    paddingHorizontal: spacing.sm + 2,
    paddingVertical: 3,
    borderRadius: radii.pill,
  },
});
