import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Icon, type IconName } from './Icon';
import { Touchable } from './Touchable';

/** Title row for a page. A back button appears for detail screens. */
export function PageHeader({
  title,
  back,
}: {
  title: string;
  back?: { fallback: '/home' | '/community' | '/more' | '/announcements' | '/events' };
}) {
  const { t } = useTranslation();
  const router = useRouter();
  return (
    <View style={styles.pageHeader}>
      {back ? (
        <Touchable
          onPress={() => (router.canGoBack() ? router.back() : router.replace(back.fallback))}
          label={t('common.back')}
          style={{ borderRadius: radii.pill }}
        >
          <View style={styles.backButton}>
            <Icon name="arrow-back" size={22} color={colors.primary} />
          </View>
        </Touchable>
      ) : null}
      <AppText variant="title" accessibilityRole="header" style={{ flexShrink: 1 }}>
        {title}
      </AppText>
    </View>
  );
}

export function SectionHeader({
  title,
  actionLabel,
  onAction,
}: {
  title: string;
  actionLabel?: string;
  onAction?: () => void;
}) {
  return (
    <View style={styles.sectionHeader}>
      <AppText variant="heading" accessibilityRole="header" style={{ flexShrink: 1 }}>
        {title}
      </AppText>
      {actionLabel && onAction ? (
        <Touchable
          onPress={onAction}
          label={`${actionLabel}: ${title}`}
          style={{ borderRadius: radii.pill }}
        >
          <View style={styles.sectionAction}>
            <AppText variant="label" weight="600" color={colors.primary}>
              {actionLabel}
            </AppText>
            <Icon name="chevron-forward" size={16} color={colors.primary} />
          </View>
        </Touchable>
      ) : null}
    </View>
  );
}

export function EmptyState({
  icon = 'leaf-outline',
  message,
}: {
  icon?: IconName;
  message: string;
}) {
  return (
    <View style={styles.empty}>
      <Icon name={icon} size={28} color={colors.textSecondary} />
      <AppText color={colors.textSecondary} style={{ textAlign: 'center' }}>
        {message}
      </AppText>
    </View>
  );
}

/** A labelled line with an icon, for date, place and organizer facts. */
export function Fact({ icon, text, lang }: { icon: IconName; text: string; lang?: 'en' | 'te' }) {
  return (
    <View style={styles.fact}>
      <Icon name={icon} size={18} color={colors.textSecondary} />
      <AppText variant="label" color={colors.textSecondary} lang={lang} style={{ flexShrink: 1 }}>
        {text}
      </AppText>
    </View>
  );
}

const styles = StyleSheet.create({
  pageHeader: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  backButton: {
    width: 44,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
    backgroundColor: colors.primarySoft,
  },
  sectionHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.md,
  },
  sectionAction: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    minHeight: 44,
    paddingHorizontal: spacing.sm,
  },
  empty: {
    alignItems: 'center',
    gap: spacing.sm,
    padding: spacing.xl,
    borderRadius: radii.lg,
    borderWidth: 1,
    borderStyle: 'dashed',
    borderColor: colors.border,
  },
  fact: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
