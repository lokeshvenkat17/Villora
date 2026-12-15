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
import { Icon, type IconName } from './Icon';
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

/** A round header button: icon plus an accessible name (never icon alone for screen readers). */
function HeaderButton({
  icon,
  label,
  onPress,
}: {
  icon: IconName;
  label: string;
  onPress: () => void;
}) {
  return (
    <Touchable onPress={onPress} label={label} style={{ borderRadius: radii.pill }}>
      <View style={styles.headerButton}>
        <Icon name={icon} size={22} color={colors.primary} />
      </View>
    </Touchable>
  );
}

/**
 * Header for every village screen: brand and tagline, a Preview label while sign-in uses test numbers,
 * notifications and account, and the selected village (presentation context only).
 */
export function TopBar() {
  const { t } = useTranslation();
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const bp = useBreakpoint();

  return (
    <View style={[styles.top, { paddingTop: insets.top }]}>
      <View style={[styles.bar, { paddingHorizontal: bp === 'compact' ? spacing.lg : spacing.xl }]}>
        <View style={[styles.barInner, { maxWidth: contentMaxWidth(bp) }]}>
          <View style={styles.brand}>
            <BrandMark size={40} />
            <View style={{ flexShrink: 1 }}>
              <View style={styles.brandRow}>
                <AppText variant="title" color={colors.primary}>
                  {t('app.name')}
                </AppText>
                <Badge label={t('preview.badge')} tone="info" />
              </View>
              {bp !== 'compact' ? (
                <AppText variant="caption" color={colors.textSecondary} numberOfLines={1}>
                  {t('app.tagline')}
                </AppText>
              ) : null}
            </View>
          </View>
          <View style={styles.actions}>
            <HeaderButton
              icon="notifications-outline"
              label={t('nav.notifications')}
              onPress={() => router.push('/notifications')}
            />
            <HeaderButton
              icon="person-circle-outline"
              label={t('more.signIn')}
              onPress={() => router.push('/sign-in')}
            />
          </View>
        </View>
        <View style={[styles.barInner, { maxWidth: contentMaxWidth(bp), paddingTop: spacing.xs }]}>
          <VillageSwitcher />
        </View>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  top: { backgroundColor: colors.surface, borderBottomWidth: 1, borderBottomColor: colors.border },
  bar: { paddingVertical: spacing.sm, alignItems: 'center' },
  barInner: {
    width: '100%',
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.md,
  },
  brand: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexShrink: 1 },
  brandRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  actions: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  headerButton: {
    width: 44,
    height: 44,
    borderRadius: radii.pill,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.primarySoft,
  },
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
