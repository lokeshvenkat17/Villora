import { useState, type ReactNode } from 'react';
import {
  Pressable,
  type AccessibilityRole,
  type AccessibilityState,
  type StyleProp,
  type ViewStyle,
} from 'react-native';

import { MIN_TARGET, colors, radii } from '../theme/tokens';

type Props = {
  onPress: () => void;
  /** Spoken name. Required: no interactive element ships without one. */
  label: string;
  role?: AccessibilityRole;
  state?: AccessibilityState;
  disabled?: boolean;
  hint?: string;
  style?: StyleProp<ViewStyle>;
  children: ReactNode;
};

/**
 * Pressable with the baseline every control needs: accessible name and role, a 44-point minimum target,
 * a pressed state, and a visible keyboard-focus ring (WCAG 2.2 focus visible).
 */
export function Touchable({
  onPress,
  label,
  role = 'button',
  state,
  disabled,
  hint,
  style,
  children,
}: Props) {
  const [focused, setFocused] = useState(false);
  return (
    <Pressable
      onPress={onPress}
      disabled={disabled}
      accessibilityRole={role}
      accessibilityLabel={label}
      accessibilityHint={hint}
      accessibilityState={{ ...state, disabled: disabled ?? false }}
      onFocus={() => setFocused(true)}
      onBlur={() => setFocused(false)}
      style={({ pressed }) => [
        {
          minHeight: MIN_TARGET,
          minWidth: MIN_TARGET,
          opacity: disabled ? 0.5 : pressed ? 0.85 : 1,
        },
        focused && {
          borderRadius: radii.md,
          outlineColor: colors.focusRing,
          outlineWidth: 3,
          outlineStyle: 'solid',
          outlineOffset: 2,
        },
        style,
      ]}
    >
      {children}
    </Pressable>
  );
}
