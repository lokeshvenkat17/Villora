import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Image, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { useLocalizer } from '../i18n/useLang';
import { useSelectedVillage } from '../state/useSelectedVillage';
import { contentMaxWidth, useBreakpoint } from '../theme/breakpoints';
import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Icon } from './Icon';
import { Touchable } from './Touchable';

const LOGO = require('../../assets/images/icon.png') as number;

export function BrandMark({ size = 36 }: { size?: number }) {
  const { t } = useTranslation();
  return (
    <Image
      source={LOGO}
      accessibilityLabel={t('a11y.logo')}
      style={{ width: size, height: size, borderRadius: size * 0.24 }}
    />
  );
}

/** Opens village selection in "switch" mode. Shows which village the screen is about. */
function VillageSwitcher() {
  const { t } = useTranslation();
  const router = useRouter();
  const localize = useLocalizer();
  const village = useSelectedVillage();
  if (!village) return null;
  const name = localize(village.name);

  return (
    <Touchable
      onPress={() => router.push({ pathname: '/village', params: { mode: 'switch' } })}
      label={t('a11y.switchVillage', { village: name.text })}
      style={{ borderRadius: radii.pill }}
    >
      <View style={styles.switcher}>
        <Icon name="location" size={18} color={colors.primary} />
        <AppText
          variant="label"
          weight="600"
          color={colors.primary}
          lang={name.lang}
          numberOfLines={1}
          style={{ flexShrink: 1 }}
        >
          {name.text}
        </AppText>
        <Icon name="chevron-down" size={16} color={colors.primary} />
      </View>
    </Touchable>
  );
}

/**
 * Header for every signed-in screen. The demo notice is permanent and cannot be dismissed, so no
 * screenshot or hand-over of the demo can be mistaken for a live service.
 */
export function TopBar() {
  const { t } = useTranslation();
  const insets = useSafeAreaInsets();
  const bp = useBreakpoint();

  return (
    <View style={[styles.top, { paddingTop: insets.top }]}>
      <View style={styles.banner} accessibilityRole="summary">
        <Icon name="information-circle" size={16} color={colors.accentText} />
        <AppText variant="caption" color={colors.accentText} style={{ flexShrink: 1 }}>
          {t('demo.banner')}
        </AppText>
      </View>
      <View style={[styles.bar, { paddingHorizontal: bp === 'compact' ? spacing.lg : spacing.xl }]}>
        <View style={[styles.barInner, { maxWidth: contentMaxWidth(bp) }]}>
          <View style={styles.brand}>
            <BrandMark />
            <AppText variant="heading" color={colors.deepGreen}>
              {t('app.name')}
            </AppText>
            <Badge label={t('demo.badge')} tone="demo" />
          </View>
          <VillageSwitcher />
        </View>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  top: { backgroundColor: colors.surface, borderBottomWidth: 1, borderBottomColor: colors.border },
  banner: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.sm,
    paddingHorizontal: spacing.lg,
    paddingVertical: 6,
    backgroundColor: colors.accentSoft,
  },
  bar: { paddingVertical: spacing.sm, alignItems: 'center' },
  barInner: {
    width: '100%',
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.md,
  },
  brand: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  switcher: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.xs + 2,
    minHeight: 44,
    paddingHorizontal: spacing.md,
    borderRadius: radii.pill,
    backgroundColor: colors.primarySoft,
    maxWidth: 220,
  },
});
