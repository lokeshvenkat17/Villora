import { StyleSheet, View } from 'react-native';

import type { Lang } from '../i18n/languages';
import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Touchable } from './Touchable';

type Props = {
  label: string;
  selected: boolean;
  onPress: () => void;
  lang?: Lang;
  /** `radio` for one-of-many filters, `checkbox` for an on/off toggle. */
  kind?: 'radio' | 'checkbox';
};

/** A filter option. Exposed as a radio or checkbox so assistive technology announces its state. */
export function Chip({ label, selected, onPress, lang, kind = 'radio' }: Props) {
  return (
    <Touchable onPress={onPress} label={label} role={kind} state={{ checked: selected, selected }}>
      <View
        style={[
          styles.chip,
          selected
            ? { backgroundColor: colors.primary, borderColor: colors.primary }
            : { backgroundColor: colors.surface, borderColor: colors.border },
        ]}
      >
        <AppText
          variant="label"
          lang={lang}
          weight={selected ? '600' : '400'}
          color={selected ? colors.onPrimary : colors.textPrimary}
        >
          {label}
        </AppText>
      </View>
    </Touchable>
  );
}

const styles = StyleSheet.create({
  chip: {
    minHeight: 44,
    paddingHorizontal: spacing.lg,
    justifyContent: 'center',
    borderRadius: radii.pill,
    borderWidth: 1,
  },
});
