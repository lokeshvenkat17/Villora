import type { ReactNode } from 'react';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { colors, radii, shadows, spacing } from '../theme/tokens';
import { Touchable } from './Touchable';

type Props = {
  children: ReactNode;
  /** When set the whole card is one control with this accessible name. */
  onPress?: () => void;
  label?: string;
  style?: StyleProp<ViewStyle>;
  /** Left accent stripe, used to show priority in addition to text. */
  stripe?: string;
};

export function Card({ children, onPress, label, style, stripe }: Props) {
  const body = (
    <View
      style={[
        styles.card,
        shadows.card,
        stripe ? { borderLeftColor: stripe, borderLeftWidth: 5 } : null,
        style,
      ]}
    >
      {children}
    </View>
  );
  if (onPress && label) {
    return (
      <Touchable onPress={onPress} label={label} style={{ borderRadius: radii.lg }}>
        {body}
      </Touchable>
    );
  }
  return body;
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surface,
    borderRadius: radii.lg,
    borderWidth: 1,
    borderColor: colors.border,
    padding: spacing.lg,
    gap: spacing.sm,
  },
});
