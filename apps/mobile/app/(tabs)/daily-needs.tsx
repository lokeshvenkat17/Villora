import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';
import { useSellers } from '../../src/api/villora';
import { AppText } from '../../src/components/AppText';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Icon } from '../../src/components/Icon';
import { CardGrid, Screen } from '../../src/components/Layout';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useLocalizer } from '../../src/i18n/useLang';
import { useDemo } from '../../src/state/DemoStateProvider';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, spacing } from '../../src/theme/tokens';

/** Shops that deliver in the selected village's mandal. */
export default function DailyNeedsScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { state } = useDemo();
  const village = useSelectedVillage();
  const localize = useLocalizer();
  const sellers = useSellers(state.villageId);
  const mandal = village ? localize(village.subdistrict).text : '';

  return (
    <Screen>
      <PageHeader title={t('dn.title')} back={{ fallback: '/home' }} />
      <AppText color={colors.textSecondary}>{t('dn.subtitle', { mandal })}</AppText>
      <Card>
        <View style={{ flexDirection: 'row', gap: spacing.sm, alignItems: 'center' }}>
          <Icon name="cash-outline" size={22} color={colors.primary} />
          <AppText style={{ flex: 1 }}>{t('dn.payOnDelivery')}</AppText>
        </View>
      </Card>
      {sellers.isPending ? (
        <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
      ) : sellers.isError ? (
        <Card>
          <AppText>{t('dn.loadError')}</AppText>
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void sellers.refetch()}
          />
        </Card>
      ) : sellers.data.length === 0 ? (
        <EmptyState icon="storefront-outline" message={t('dn.noSellers')} />
      ) : (
        <CardGrid>
          {sellers.data.map((s) => (
            <Card
              key={s.id}
              stripe={colors.accent}
              label={s.shopName}
              onPress={() =>
                router.push({
                  pathname: '/shop/[sellerId]',
                  params: { sellerId: s.id, name: s.shopName },
                })
              }
            >
              <View style={{ flexDirection: 'row', gap: spacing.md, alignItems: 'center' }}>
                <Icon name="storefront" size={28} color={colors.gold} />
                <View style={{ flex: 1 }}>
                  <AppText variant="heading">{s.shopName}</AppText>
                  <AppText variant="caption" color={colors.textSecondary}>
                    {t('dn.productCount', { count: Number(s.productCount) })}
                  </AppText>
                </View>
                <Icon name="chevron-forward" size={20} color={colors.textSecondary} />
              </View>
            </Card>
          ))}
        </CardGrid>
      )}
    </Screen>
  );
}
