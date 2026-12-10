import { Ionicons } from '@expo/vector-icons';
import type { ComponentProps } from 'react';

import { colors } from '../theme/tokens';

export type IconName = ComponentProps<typeof Ionicons>['name'];

/** Decorative icon: hidden from assistive technology. Meaning must also be carried by text. */
export function Icon({
  name,
  size = 20,
  color = colors.textPrimary,
}: {
  name: IconName;
  size?: number;
  color?: string;
}) {
  return (
    <Ionicons
      name={name}
      size={size}
      color={color}
      accessible={false}
      importantForAccessibility="no"
      accessibilityElementsHidden
    />
  );
}
