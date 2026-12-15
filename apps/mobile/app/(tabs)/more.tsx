import { useRouter } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AppText } from '../../src/components/AppText';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Icon, type IconName } from '../../src/components/Icon';
import { LanguageSwitcher } from '../../src/components/LanguageSwitcher';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { Touchable } from '../../src/components/Touchable';
import { useDemo } from '../../src/state/DemoStateProvider';
import { colors, radii, spacing } from '../../src/theme/tokens';

type Destination =
  | '/profile'
  | '/directory'
  | '/announcements'
  | '/events'
  | '/about'
  | '/sign-in'
  | '/daily-needs'
  | '/orders'
  | '/seller'
  | '/delivery';

function MenuRow({ icon, label, onPress }: { icon: IconName; label: string; onPress: () => void }) {
  return (
    <Touchable onPress={onPress} label={label} style={{ borderRadius: radii.md }}>
      <View style={styles.menuRow}>
        <Icon name={icon} size={22} color={colors.primary} />
        <AppText weight="600" style={{ flex: 1 }}>
          {label}
        </AppText>
        <Icon name="chevron-forward" size={18} color={colors.textSecondary} />
      </View>
    </Touchable>
  );
}

export default function MoreScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { actions } = useDemo();
  const [confirmingReset, setConfirmingReset] = useState(false);

  const go = (href: Destination) => () => router.push(href);

  const reset = async () => {
    await actions.resetDemo();
    router.replace('/welcome');
  };

  return (
    <Screen>
      <PageHeader title={t('more.title')} />

      <Card style={{ padding: spacing.sm }}>
        <MenuRow icon="basket-outline" label={t('more.dailyNeeds')} onPress={go('/daily-needs')} />
        <MenuRow icon="receipt-outline" label={t('more.orders')} onPress={go('/orders')} />
        <MenuRow icon="person-circle-outline" label={t('more.profile')} onPress={go('/profile')} />
        <MenuRow
          icon="information-circle-outline"
          label={t('more.villageInfo')}
          onPress={go('/directory')}
        />
        <MenuRow
          icon="megaphone-outline"
          label={t('more.announcements')}
          onPress={go('/announcements')}
        />
        <MenuRow icon="calendar-outline" label={t('more.events')} onPress={go('/events')} />
        <MenuRow
          icon="swap-horizontal-outline"
          label={t('more.switchVillage')}
          onPress={() => router.push({ pathname: '/village', params: { mode: 'switch' } })}
        />
        <MenuRow icon="log-in-outline" label={t('more.signIn')} onPress={go('/sign-in')} />
        <MenuRow icon="information-outline" label={t('more.about')} onPress={go('/about')} />
      </Card>

      <Card style={{ padding: spacing.sm }}>
        <AppText variant="heading" accessibilityRole="header" style={{ padding: spacing.sm }}>
          {t('more.partners')}
        </AppText>
        <MenuRow icon="storefront-outline" label={t('more.seller')} onPress={go('/seller')} />
        <MenuRow icon="bicycle-outline" label={t('more.delivery')} onPress={go('/delivery')} />
      </Card>

      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('more.language')}
        </AppText>
        <LanguageSwitcher />
      </Card>

      <Card>
        {confirmingReset ? (
          <>
            <AppText>{t('more.resetHelp')}</AppText>
            <View style={styles.actions}>
              <Button
                label={t('more.resetConfirm')}
                variant="primary"
                icon="refresh"
                onPress={reset}
              />
              <Button
                label={t('more.cancel')}
                variant="secondary"
                onPress={() => setConfirmingReset(false)}
              />
            </View>
          </>
        ) : (
          <Button
            label={t('more.reset')}
            variant="secondary"
            icon="refresh"
            onPress={() => setConfirmingReset(true)}
          />
        )}
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  menuRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.md,
    minHeight: 52,
    paddingHorizontal: spacing.md,
  },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
