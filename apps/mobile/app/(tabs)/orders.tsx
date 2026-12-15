import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { fetchMe, meKey } from '../../src/api/account';
import { cancelOrder, useMyOrders } from '../../src/api/villora';
import { AppText } from '../../src/components/AppText';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Screen } from '../../src/components/Layout';
import { OrderCard } from '../../src/components/OrderCard';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { SignInPanel } from '../../src/components/SignInPanel';
import { colors } from '../../src/theme/tokens';

/** The signed-in customer's orders with status history; cancel is offered only while the shop has not accepted. */
export default function OrdersScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, retry: false });
  const orders = useMyOrders(Boolean(me.data));
  const [notice, setNotice] = useState<string | null>(null);
  const cancel = useMutation({
    mutationFn: cancelOrder,
    onSuccess: async (result) => {
      setNotice(result.ok ? null : t('orders.changed'));
      await queryClient.invalidateQueries({ queryKey: ['session', 'orders'] });
    },
  });

  return (
    <Screen>
      <PageHeader title={t('orders.title')} back={{ fallback: '/home' }} />
      {me.isPending ? (
        <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
      ) : !me.data ? (
        <>
          <AppText>{t('orders.signIn')}</AppText>
          <SignInPanel />
        </>
      ) : orders.isPending ? (
        <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
      ) : orders.isError ? (
        <Card>
          <AppText>{t('dn.loadError')}</AppText>
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void orders.refetch()}
          />
        </Card>
      ) : orders.data.length === 0 ? (
        <EmptyState icon="receipt-outline" message={t('orders.empty')} />
      ) : (
        <>
          {notice ? (
            <AppText color={colors.danger} accessibilityLiveRegion="assertive">
              {notice}
            </AppText>
          ) : null}
          {orders.data.map((order) => (
            <OrderCard key={order.id} order={order} showContact>
              {order.status === 'placed' ? (
                <Button
                  label={t('orders.cancel')}
                  variant="secondary"
                  icon="close"
                  disabled={cancel.isPending}
                  onPress={() => cancel.mutate(order.id)}
                />
              ) : null}
            </OrderCard>
          ))}
        </>
      )}
    </Screen>
  );
}
