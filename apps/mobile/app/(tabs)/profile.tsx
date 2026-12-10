import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Icon } from '../../src/components/Icon';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import { useLocalizer } from '../../src/i18n/useLang';
import { useDemo } from '../../src/state/DemoStateProvider';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, spacing } from '../../src/theme/tokens';

/**
 * Sample relationships shown for the demo user. They illustrate that one person can follow several
 * villages with different intents; none of them is verified residence or grants any permission.
 */
const DEMO_INTENTS = ['resident', 'nativeAway'] as const;

export default function ProfileScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const localize = useLocalizer();
  const content = useContent();
  const selected = useSelectedVillage();
  const { actions } = useDemo();
  if (!selected) return null;

  const villages = content.villages();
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
            <AppText variant="title">{t('profile.demoUser')}</AppText>
            <AppText variant="label" color={colors.textSecondary}>
              {t('profile.sampleAccount')}
            </AppText>
            <Badge label={t('demo.badge')} tone="demo" icon="flask" />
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
      </Card>

      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('profile.yourVillages')}
        </AppText>
        {villages.map((village, index) => {
          const name = localize(village.name);
          const intent = DEMO_INTENTS[index] ?? 'follower';
          return (
            <View key={village.id} style={styles.villageRow}>
              <View style={{ flex: 1, gap: 2 }}>
                <AppText weight="600" lang={name.lang}>
                  {name.text}
                </AppText>
                <AppText variant="caption" color={colors.textSecondary}>
                  {t(`profile.intent.${intent}`)}
                </AppText>
              </View>
              {village.id === selected.id ? (
                <Badge label={t('village.selected')} tone="success" icon="checkmark-circle" />
              ) : (
                <Button
                  label={t('village.select', { name: name.text })}
                  variant="secondary"
                  onPress={() => actions.selectVillage(village.id)}
                />
              )}
            </View>
          );
        })}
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
  villageRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.md,
    flexWrap: 'wrap',
  },
  privacy: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
