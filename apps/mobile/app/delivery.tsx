import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { fetchMe, meKey, signOut } from '../src/api/account';
import {
  agentKey,
  availableDeliveries,
  claimDelivery,
  completeDelivery,
  fetchAgentProfile,
  myDeliveries,
  rupees,
  type Order,
} from '../src/api/villora';
import { AppText } from '../src/components/AppText';
import { Button } from '../src/components/Button';
import { Card } from '../src/components/Card';
import { Chip } from '../src/components/Chip';
import { Screen } from '../src/components/Layout';
import { OrderCard } from '../src/components/OrderCard';
import { EmptyState, PageHeader } from '../src/components/Sections';
import { SignInPanel } from '../src/components/SignInPanel';
import { useLang } from '../src/i18n/useLang';
import { colors, spacing } from '../src/theme/tokens';

function Dashboard() {
  const { t } = useTranslation();
  const lang = useLang();
  const queryClient = useQueryClient();
  const [tab, setTab] = useState<'available' | 'mine'>('available');
  const [notice, setNotice] = useState<string | null>(null);
  const available = useQuery({
    queryKey: [...agentKey, 'available'],
    queryFn: availableDeliveries,
    refetchInterval: 30_000,
  });
  const mine = useQuery({ queryKey: [...agentKey, 'mine'], queryFn: myDeliveries });
  const refresh = () => queryClient.invalidateQueries({ queryKey: agentKey });
  const claim = useMutation({
    mutationFn: claimDelivery,
    onSuccess: (result) => {
      setNotice(result.ok ? null : t('agent.taken'));
      if (result.ok) setTab('mine');
    },
    onSettled: refresh,
  });
  // The amount sent is the order total the server holds; the server refuses any other amount.
  const deliver = useMutation({
    mutationFn: ({ order, method }: { order: Order; method: 'cash' | 'upi' }) =>
      completeDelivery(order.id, method, Number(order.totalPaise)),
    onSettled: refresh,
  });

  const list = tab === 'available' ? available : mine;
  return (
    <>
      <View style={styles.chips}>
        <Chip
          label={t('agent.available')}
          selected={tab === 'available'}
          onPress={() => setTab('available')}
        />
        <Chip label={t('agent.mine')} selected={tab === 'mine'} onPress={() => setTab('mine')} />
      </View>
      {notice ? (
        <AppText color={colors.danger} accessibilityLiveRegion="assertive">
          {notice}
        </AppText>
      ) : null}
      {list.isPending ? (
        <AppText>{t('common.loading')}</AppText>
      ) : list.isError ? (
        <Button label={t('common.retry')} variant="secondary" onPress={() => void list.refetch()} />
      ) : list.data.length === 0 ? (
        <EmptyState
          icon="bicycle-outline"
          message={tab === 'available' ? t('agent.noAvailable') : t('agent.noMine')}
        />
      ) : (
        list.data.map((o) => (
          <OrderCard key={o.id} order={o} showContact={tab === 'mine'}>
            {tab === 'available' ? (
              <>
                <AppText variant="caption" color={colors.textSecondary}>
                  {t('agent.addressAfterClaim')}
                </AppText>
                <Button
                  label={t('agent.claim')}
                  icon="bicycle"
                  disabled={claim.isPending}
                  onPress={() => claim.mutate(o.id)}
                />
              </>
            ) : o.status === 'out_for_delivery' ? (
              <>
                <AppText weight="700">
                  {t('agent.collect', { amount: rupees(Number(o.totalPaise), lang) })}
                </AppText>
                <View style={styles.chips}>
                  <Button
                    label={t('agent.markCash')}
                    icon="cash-outline"
                    disabled={deliver.isPending}
                    onPress={() => deliver.mutate({ order: o, method: 'cash' })}
                  />
                  <Button
                    label={t('agent.markUpi')}
                    variant="secondary"
                    icon="phone-portrait-outline"
                    disabled={deliver.isPending}
                    onPress={() => deliver.mutate({ order: o, method: 'upi' })}
                  />
                </View>
              </>
            ) : null}
          </OrderCard>
        ))
      )}
    </>
  );
}

/** Delivery partner portal: its own sign-in entry; opens only for an active agent record on the server. */
export default function DeliveryScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, retry: false });
  const profile = useQuery({
    queryKey: [...agentKey, 'me'],
    queryFn: fetchAgentProfile,
    enabled: Boolean(me.data),
    retry: false,
  });
  const insets = useSafeAreaInsets();
  const leave = useMutation({
    mutationFn: signOut,
    onSettled: () => {
      queryClient.setQueryData(meKey, null);
      queryClient.removeQueries({ queryKey: ['session'] });
    },
  });

  return (
    <View style={{ flex: 1, paddingTop: insets.top, backgroundColor: colors.background }}>
      <Screen>
        <PageHeader
          title={t(
            profile.data && profile.data !== 'not_an_agent' ? 'agent.title' : 'agent.signInTitle',
          )}
          back={{ fallback: '/more' }}
        />
        {me.isPending ? (
          <AppText>{t('common.loading')}</AppText>
        ) : !me.data ? (
          <SignInPanel title={t('agent.signInTitle')} />
        ) : profile.isPending ? (
          <AppText>{t('common.loading')}</AppText>
        ) : profile.isError ? (
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void profile.refetch()}
          />
        ) : profile.data === 'not_an_agent' ? (
          <Card>
            <AppText>{t('agent.notAgent')}</AppText>
          </Card>
        ) : (
          <Dashboard />
        )}
        {me.data ? (
          <Button
            label={t('seller.signOut')}
            variant="secondary"
            icon="log-out-outline"
            onPress={() => leave.mutate()}
          />
        ) : null}
      </Screen>
    </View>
  );
}

const styles = StyleSheet.create({
  chips: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
