import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, TextInput, View } from 'react-native';
import { fetchMe, meKey } from '../../../src/api/account';
import {
  newIdempotencyKey,
  placeOrder,
  rupees,
  useProducts,
  type Product,
} from '../../../src/api/villora';
import { AppText } from '../../../src/components/AppText';
import { Button } from '../../../src/components/Button';
import { Card } from '../../../src/components/Card';
import { Icon } from '../../../src/components/Icon';
import { Screen } from '../../../src/components/Layout';
import { EmptyState, PageHeader } from '../../../src/components/Sections';
import { SignInPanel, inputStyle } from '../../../src/components/SignInPanel';
import { Touchable } from '../../../src/components/Touchable';
import { useLang } from '../../../src/i18n/useLang';
import { useDemo } from '../../../src/state/DemoStateProvider';
import { colors, radii, spacing } from '../../../src/theme/tokens';

type Cart = Record<string, number>;

function Stepper({
  product,
  count,
  onChange,
}: {
  product: Product;
  count: number;
  onChange: (n: number) => void;
}) {
  const { t } = useTranslation();
  if (count === 0) {
    return (
      <Button label={t('dn.add')} icon="add" variant="secondary" onPress={() => onChange(1)} />
    );
  }
  return (
    <View style={styles.stepper}>
      <Touchable
        label={t('dn.decrease', { name: product.name })}
        onPress={() => onChange(count - 1)}
        style={styles.stepButton}
      >
        <Icon name="remove" size={22} color={colors.onPrimary} />
      </Touchable>
      <AppText
        weight="700"
        accessibilityLabel={t('dn.inCart', { count })}
        style={{ minWidth: 28, textAlign: 'center' }}
      >
        {count}
      </AppText>
      <Touchable
        label={t('dn.increase', { name: product.name })}
        onPress={() => onChange(Math.min(99, count + 1))}
        style={styles.stepButton}
        disabled={count >= 99}
      >
        <Icon name="add" size={22} color={colors.onPrimary} />
      </Touchable>
    </View>
  );
}

/**
 * One shop: products by category, a cart, and checkout. Prices shown are the server's; the server recomputes the
 * total when the order is placed. The idempotency key lives for one checkout, so a retried tap cannot double-order.
 */
export default function ShopScreen() {
  const { t } = useTranslation();
  const lang = useLang();
  const router = useRouter();
  const queryClient = useQueryClient();
  const { sellerId, name } = useLocalSearchParams<{ sellerId: string; name?: string }>();
  const { state } = useDemo();
  const products = useProducts(sellerId);
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, retry: false });
  const [cart, setCart] = useState<Cart>({});
  const [checkingOut, setCheckingOut] = useState(false);
  const [address, setAddress] = useState('');
  const [phone, setPhone] = useState('');
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [placedId, setPlacedId] = useState<string | null>(null);
  const attemptKey = useRef<string>(newIdempotencyKey());

  const byId = useMemo(() => new Map((products.data ?? []).map((p) => [p.id, p])), [products.data]);
  const lines = Object.entries(cart).filter(([id, q]) => q > 0 && byId.has(id));
  const count = lines.reduce((sum, [, q]) => sum + q, 0);
  const total = lines.reduce((sum, [id, q]) => sum + Number(byId.get(id)!.pricePaise) * q, 0);
  const categories = useMemo(() => {
    const groups = new Map<string, Product[]>();
    for (const p of products.data ?? [])
      groups.set(p.category, [...(groups.get(p.category) ?? []), p]);
    return [...groups.entries()];
  }, [products.data]);

  const submit = useMutation({
    mutationFn: () =>
      placeOrder(
        {
          sellerId,
          villageId: state.villageId ?? '',
          items: lines.map(([productId, quantity]) => ({ productId, quantity })),
          deliveryAddress: address,
          contactPhone: phone,
          note,
        },
        attemptKey.current,
      ),
    onSuccess: async (result) => {
      if (result.ok) {
        setPlacedId(result.data.id);
        setCart({});
        setCheckingOut(false);
        attemptKey.current = newIdempotencyKey();
        await queryClient.invalidateQueries({ queryKey: ['session', 'orders'] });
        return;
      }
      const field = Object.keys(result.problem.errors ?? {})[0];
      const reason = result.problem.errors?.[field ?? '']?.[0];
      if (field === 'deliveryAddress') setError(t('dn.error.address'));
      else if (field === 'contactPhone') setError(t('dn.error.phone'));
      else if (reason === 'product_unavailable') {
        setError(t('dn.error.unavailable'));
        await products.refetch();
      } else if (result.problem.code === 'too_many_open_orders') setError(t('dn.error.tooMany'));
      else setError(t('dn.error.generic'));
    },
    onError: () => setError(t('dn.error.generic')),
  });

  return (
    <Screen>
      <PageHeader title={name ?? t('dn.title')} back={{ fallback: '/home' }} />
      {placedId ? (
        <Card stripe={colors.primary}>
          <AppText accessibilityLiveRegion="polite" weight="600">
            {t('dn.placed')}
          </AppText>
          <Button
            label={t('dn.viewOrders')}
            icon="receipt-outline"
            onPress={() => router.push('/orders')}
          />
        </Card>
      ) : null}

      {products.isPending ? (
        <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
      ) : products.isError ? (
        <Card>
          <AppText>{t('dn.loadError')}</AppText>
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void products.refetch()}
          />
        </Card>
      ) : products.data.length === 0 ? (
        <EmptyState icon="basket-outline" message={t('dn.noProducts')} />
      ) : (
        categories.map(([category, items]) => (
          <View key={category} style={{ gap: spacing.sm }}>
            <AppText variant="heading" accessibilityRole="header">
              {t(`dn.category.${category}` as never)}
            </AppText>
            {items.map((p) => (
              <Card key={p.id}>
                <View style={styles.productRow}>
                  <View style={{ flex: 1, gap: 2 }}>
                    <AppText weight="600">{p.name}</AppText>
                    <AppText variant="caption" color={colors.textSecondary}>
                      {p.unit} · {rupees(Number(p.pricePaise), lang)}
                    </AppText>
                  </View>
                  <Stepper
                    product={p}
                    count={cart[p.id] ?? 0}
                    onChange={(n) => setCart((c) => ({ ...c, [p.id]: n }))}
                  />
                </View>
              </Card>
            ))}
          </View>
        ))
      )}

      {count > 0 && !checkingOut ? (
        <Card stripe={colors.accent}>
          <AppText weight="700" accessibilityLiveRegion="polite">
            {t('dn.cartSummary', { count, total: rupees(total, lang) })}
          </AppText>
          <Button
            label={t('dn.checkout')}
            variant="accent"
            icon="arrow-forward"
            onPress={() => setCheckingOut(true)}
          />
        </Card>
      ) : null}

      {checkingOut && count > 0 ? (
        me.data ? (
          <Card>
            <AppText variant="heading" accessibilityRole="header">
              {t('dn.cartSummary', { count, total: rupees(total, lang) })}
            </AppText>
            <AppText variant="label" weight="600">
              {t('dn.address')}
            </AppText>
            <TextInput
              value={address}
              onChangeText={(v) => {
                setAddress(v);
                setError(null);
              }}
              accessibilityLabel={t('dn.address')}
              placeholder={t('dn.addressHint')}
              placeholderTextColor={colors.textSecondary}
              maxLength={300}
              multiline
              style={[inputStyle, { minHeight: 72 }]}
            />
            <AppText variant="label" weight="600">
              {t('dn.phone')}
            </AppText>
            <TextInput
              value={phone}
              onChangeText={(v) => {
                setPhone(v);
                setError(null);
              }}
              accessibilityLabel={t('dn.phone')}
              keyboardType="phone-pad"
              autoComplete="tel"
              maxLength={20}
              style={inputStyle}
            />
            <AppText variant="label" weight="600">
              {t('dn.note')}
            </AppText>
            <TextInput
              value={note}
              onChangeText={setNote}
              accessibilityLabel={t('dn.note')}
              maxLength={300}
              style={inputStyle}
            />
            <AppText variant="caption" color={colors.textSecondary}>
              {t('dn.privacy')}
            </AppText>
            <AppText variant="caption" color={colors.textSecondary}>
              {t('dn.payOnDelivery')}
            </AppText>
            {error ? (
              <AppText color={colors.danger} accessibilityLiveRegion="assertive">
                {error}
              </AppText>
            ) : null}
            <Button
              label={
                submit.isPending ? t('dn.placing') : t('dn.place', { total: rupees(total, lang) })
              }
              variant="accent"
              icon="checkmark"
              disabled={submit.isPending}
              onPress={() => submit.mutate()}
            />
          </Card>
        ) : (
          <>
            <AppText>{t('dn.signInToOrder')}</AppText>
            <SignInPanel />
          </>
        )
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  productRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  stepper: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stepButton: {
    width: 44,
    height: 44,
    borderRadius: radii.pill,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.primary,
  },
});
