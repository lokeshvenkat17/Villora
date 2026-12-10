import { StyleSheet, View } from 'react-native';

import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Icon, type IconName } from './Icon';
import { Touchable } from './Touchable';

type Variant = 'primary' | 'secondary' | 'accent';

const palette: Record<Variant, { bg: string; fg: string; border: string }> = {
  primary: { bg: colors.primary, fg: colors.onPrimary, border: colors.primary },
  secondary: { bg: colors.surface, fg: colors.primary, border: colors.border },
  // Orange fails contrast as text on light surfaces, so it carries dark text instead.
  accent: { bg: colors.accent, fg: colors.onAccent, border: colors.accent },
};

type Props = {
  label: string;
  onPress: () => void;
  variant?: Variant;
  icon?: IconName;
  disabled?: boolean;
  fullWidth?: boolean;
  selected?: boolean;
};

export function Button({
  label,
  onPress,
  variant = 'primary',
  icon,
  disabled,
  fullWidth,
  selected,
}: Props) {
  const p = palette[variant];
  return (
    <Touchable
      onPress={onPress}
      label={label}
      disabled={disabled}
      state={selected === undefined ? undefined : { selected }}
      style={{ alignSelf: fullWidth ? 'stretch' : 'flex-start' }}
    >
      <View style={[styles.base, { backgroundColor: p.bg, borderColor: p.border }]}>
        {icon ? <Icon name={icon} size={20} color={p.fg} /> : null}
        <AppText variant="label" weight="600" color={p.fg} style={styles.text}>
          {label}
        </AppText>
      </View>
    </Touchable>
  );
}

const styles = StyleSheet.create({
  base: {
    minHeight: 48,
    paddingHorizontal: spacing.xl,
    paddingVertical: spacing.sm,
    borderRadius: radii.pill,
    borderWidth: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.sm,
  },
  text: { textAlign: 'center', flexShrink: 1 },
});
