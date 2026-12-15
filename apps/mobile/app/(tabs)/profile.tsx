import { useQuery } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';
import { fetchMe, meKey } from '../../src/api/account';
import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Icon } from '../../src/components/Icon';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { useLocalizer } from '../../src/i18n/useLang';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, spacing } from '../../src/theme/tokens';

/** The account (from the server when signed in), the selected village and privacy notes. */
export default function ProfileScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const localize = useLocalizer();
  const selected = useSelectedVillage();
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, retry: false });
  if (!selected) return null;
  const selectedName = localize(selected.name);

  return (
    <Screen>
      <PageHeader title={t('profile.title')} back={{ fallback: '/more' }} />
      <Card>
        <View style={styles.identity}>
          <View
            style={styles.avatar}
            accessibilityElementsHidden
            importantForAccessibility="no-hide-descendants"
          >
            <Icon name="person" size={32} color={colors.primary} />
          </View>
          <View style={{ flex: 1, gap: spacing.xs }}>
            {me.data ? (
              <>
                <AppText variant="title">{me.data.profile.displayName}</AppText>
                <Badge label={t('profile.signedInAs')} tone="success" icon="checkmark-circle" />
              </>
            ) : (
              <>
                <AppText variant="title">{t('profile.signedOut')}</AppText>
                <Button
                  label={t('more.signIn')}
                  variant="secondary"
                  icon="log-in-outline"
                  onPress={() => router.push('/sign-in')}
                />
              </>
            )}
          </View>
        </View>
      </Card>
      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('profile.selectedVillage')}
        </AppText>
        <View style={styles.selected}>
          <Icon name="location" size={20} color={colors.primary} />
          <AppText variant="heading" color={colors.primary} lang={selectedName.lang}>
            {selectedName.text}
          </AppText>
        </View>
        <Button
          label={t('more.switchVillage')}
          variant="secondary"
          icon="swap-horizontal-outline"
          onPress={() => router.push({ pathname: '/village', params: { mode: 'switch' } })}
        />
        <AppText variant="caption" color={colors.textSecondary}>
          {t('village.contextNote')}
        </AppText>
        <AppText variant="caption" color={colors.textSecondary}>
          {t('profile.privacyFollow')}
        </AppText>
      </Card>
      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('profile.privacyTitle')}
        </AppText>
        <View style={styles.privacy}>
          <Icon name="shield-checkmark-outline" size={20} color={colors.primary} />
          <AppText style={{ flex: 1 }}>{t('profile.privacyPhone')}</AppText>
        </View>
        <AppText variant="caption" color={colors.accentText}>
          {t('profile.authNote')}
        </AppText>
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.lg },
  avatar: {
    width: 64,
    height: 64,
    borderRadius: 32,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.primarySoft,
  },
  selected: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  privacy: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
