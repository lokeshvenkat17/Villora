import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';
import { rupees, type Order } from '../api/villora';
import { useLang } from '../i18n/useLang';
import { colors, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge, type BadgeTone } from './Badge';
import { Card } from './Card';

const TONES: Record<string, BadgeTone> = {
  placed: 'info',
  accepted: 'info',
  out_for_delivery: 'important',
  delivered: 'success',
  rejected: 'neutral',
  cancelled: 'neutral',
};

/** One order: status in words (never colour alone), items, total and, for parties who may see it, the address. */
export function OrderCard({
  order,
  showContact = false,
  children,
}: {
  order: Order;
  showContact?: boolean;
  children?: React.ReactNode;
}) {
  const { t } = useTranslation();
  const lang = useLang();
  const when = new Intl.DateTimeFormat(lang === 'te' ? 'te-IN' : 'en-IN', {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'Asia/Kolkata',
  }).format(new Date(order.placedAt));

  return (
    <Card>
      <View style={styles.row}>
        <AppText variant="heading" style={{ flex: 1 }}>
          {order.shopName}
        </AppText>
        <Badge
          label={t(`orders.status.${order.status}` as never)}
          tone={TONES[order.status] ?? 'neutral'}
        />
      </View>
      <AppText variant="caption" color={colors.textSecondary}>
        {t('orders.placedAt', { time: when })}
      </AppText>
      {order.items.map((item) => (
        <View key={item.productId} style={styles.row}>
          <AppText style={{ flex: 1 }}>
            {item.quantity} × {item.name} ({item.unit})
          </AppText>
          <AppText>{rupees(Number(item.lineTotalPaise), lang)}</AppText>
        </View>
      ))}
      <AppText weight="700">
        {t('orders.total', { total: rupees(Number(order.totalPaise), lang) })}
      </AppText>
      {order.rejectReason ? (
        <AppText color={colors.textSecondary}>
          {t('orders.reason', { reason: order.rejectReason })}
        </AppText>
      ) : null}
      {order.paymentMethod && order.collectedPaise != null ? (
        <AppText color={colors.textSecondary}>
          {t('orders.paid', {
            method: t(`orders.method.${order.paymentMethod}` as never),
            amount: rupees(Number(order.collectedPaise), lang),
          })}
        </AppText>
      ) : null}
      {showContact && order.deliveryAddress ? (
        <View style={{ gap: spacing.xs }}>
          <AppText>{t('seller.deliverTo', { address: order.deliveryAddress })}</AppText>
          <AppText>{t('seller.phone', { phone: order.contactPhone })}</AppText>
          {order.note ? (
            <AppText color={colors.textSecondary}>{t('seller.note', { note: order.note })}</AppText>
          ) : null}
        </View>
      ) : null}
      {children}
    </Card>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
});
