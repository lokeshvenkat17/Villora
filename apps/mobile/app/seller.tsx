import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, TextInput, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { fetchMe, meKey, signOut } from '../src/api/account';
import {
  acceptOrder,
  fetchSellerProfile,
  rejectOrder,
  rupees,
  saveProduct,
  sellerKey,
  sellerOrders,
  sellerProducts,
  type Product,
} from '../src/api/villora';
import { AppText } from '../src/components/AppText';
import { Badge } from '../src/components/Badge';
import { Button } from '../src/components/Button';
import { Card } from '../src/components/Card';
import { Chip } from '../src/components/Chip';
import { Screen } from '../src/components/Layout';
import { OrderCard } from '../src/components/OrderCard';
import { EmptyState, PageHeader } from '../src/components/Sections';
import { SignInPanel, inputStyle } from '../src/components/SignInPanel';
import { useLang } from '../src/i18n/useLang';
import { colors, spacing } from '../src/theme/tokens';

const CATEGORIES = ['groceries', 'vegetables', 'fruits', 'dairy', 'household', 'other'] as const;

type Draft = {
  id?: string;
  version?: number;
  name: string;
  unit: string;
  category: string;
  price: string;
  available: boolean;
};

const emptyDraft: Draft = { name: '', unit: '', category: 'groceries', price: '', available: true };

function ProductForm({ draft, onDone }: { draft: Draft; onDone: () => void }) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [form, setForm] = useState<Draft>(draft);
  const [error, setError] = useState<string | null>(null);
  const save = useMutation({
    mutationFn: () => {
      const rupeesValue = Number(form.price.replace(',', '.'));
      return saveProduct(
        {
          name: form.name,
          unit: form.unit,
          category: form.category,
          pricePaise: Number.isFinite(rupeesValue) ? Math.round(rupeesValue * 100) : 0,
          available: form.available,
          version: form.version,
        },
        form.id,
      );
    },
    onSuccess: async (result) => {
      if (result.ok) {
        await queryClient.invalidateQueries({ queryKey: [...sellerKey, 'products'] });
        onDone();
        return;
      }
      if (result.status === 409) {
        setError(t('seller.changed'));
        await queryClient.invalidateQueries({ queryKey: [...sellerKey, 'products'] });
      } else setError(t('seller.invalid'));
    },
  });
  const field = (key: 'name' | 'unit' | 'price', label: string, numeric = false) => (
    <>
      <AppText variant="label" weight="600">
        {label}
      </AppText>
      <TextInput
        value={form[key]}
        onChangeText={(v) => setForm((f) => ({ ...f, [key]: v }))}
        accessibilityLabel={label}
        keyboardType={numeric ? 'decimal-pad' : 'default'}
        maxLength={key === 'name' ? 80 : 30}
        style={inputStyle}
      />
    </>
  );
  return (
    <Card stripe={colors.accent}>
      {field('name', t('seller.name'))}
      {field('unit', t('seller.unit'))}
      {field('price', t('seller.price'), true)}
      <AppText variant="label" weight="600">
        {t('seller.category')}
      </AppText>
      <View style={styles.chips}>
        {CATEGORIES.map((c) => (
          <Chip
            key={c}
            label={t(`dn.category.${c}`)}
            selected={form.category === c}
            onPress={() => setForm((f) => ({ ...f, category: c }))}
          />
        ))}
      </View>
      <View style={styles.chips}>
        <Chip
          label={t('seller.available')}
          selected={form.available}
          onPress={() => setForm((f) => ({ ...f, available: true }))}
        />
        <Chip
          label={t('seller.unavailable')}
          selected={!form.available}
          onPress={() => setForm((f) => ({ ...f, available: false }))}
        />
      </View>
      {error ? (
        <AppText color={colors.danger} accessibilityLiveRegion="assertive">
          {error}
        </AppText>
      ) : null}
      <View style={styles.chips}>
        <Button
          label={t('seller.save')}
          icon="checkmark"
          disabled={save.isPending}
          onPress={() => save.mutate()}
        />
        <Button label={t('seller.cancel')} variant="secondary" onPress={onDone} />
      </View>
    </Card>
  );
}

function Dashboard({ commission }: { commission: number }) {
  const { t } = useTranslation();
  const lang = useLang();
  const queryClient = useQueryClient();
  const [tab, setTab] = useState<'orders' | 'products'>('orders');
  const [editing, setEditing] = useState<Draft | null>(null);
  const [rejecting, setRejecting] = useState<{ id: string; reason: string } | null>(null);
  const orders = useQuery({
    queryKey: [...sellerKey, 'orders'],
    queryFn: sellerOrders,
    refetchInterval: 30_000,
  });
  const products = useQuery({ queryKey: [...sellerKey, 'products'], queryFn: sellerProducts });
  const refresh = () => queryClient.invalidateQueries({ queryKey: [...sellerKey, 'orders'] });
  const accept = useMutation({ mutationFn: acceptOrder, onSettled: refresh });
  const reject = useMutation({
    mutationFn: (r: { id: string; reason: string }) => rejectOrder(r.id, r.reason),
    onSettled: refresh,
  });

  return (
    <>
      <AppText color={colors.textSecondary}>
        {t('seller.commission', { percent: commission / 100 })}
      </AppText>
      <View style={styles.chips}>
        <Chip
          label={t('seller.orders')}
          selected={tab === 'orders'}
          onPress={() => setTab('orders')}
        />
        <Chip
          label={t('seller.products')}
          selected={tab === 'products'}
          onPress={() => setTab('products')}
        />
      </View>
      {tab === 'orders' ? (
        orders.isPending ? (
          <AppText>{t('common.loading')}</AppText>
        ) : orders.isError ? (
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void orders.refetch()}
          />
        ) : orders.data.length === 0 ? (
          <EmptyState icon="receipt-outline" message={t('seller.noOrders')} />
        ) : (
          orders.data.map((o) => (
            <OrderCard key={o.id} order={o} showContact>
              {o.status === 'placed' ? (
                rejecting?.id === o.id ? (
                  <>
                    <TextInput
                      value={rejecting.reason}
                      onChangeText={(reason) => setRejecting({ id: o.id, reason })}
                      accessibilityLabel={t('seller.rejectReason')}
                      placeholder={t('seller.rejectReason')}
                      placeholderTextColor={colors.textSecondary}
                      maxLength={300}
                      style={inputStyle}
                    />
                    <View style={styles.chips}>
                      <Button
                        label={t('seller.confirmReject')}
                        variant="secondary"
                        disabled={reject.isPending || rejecting.reason.trim().length < 3}
                        onPress={() => {
                          reject.mutate(rejecting);
                          setRejecting(null);
                        }}
                      />
                      <Button
                        label={t('seller.cancel')}
                        variant="secondary"
                        onPress={() => setRejecting(null)}
                      />
                    </View>
                  </>
                ) : (
                  <View style={styles.chips}>
                    <Button
                      label={t('seller.accept')}
                      icon="checkmark"
                      disabled={accept.isPending}
                      onPress={() => accept.mutate(o.id)}
                    />
                    <Button
                      label={t('seller.reject')}
                      variant="secondary"
                      icon="close"
                      onPress={() => setRejecting({ id: o.id, reason: '' })}
                    />
                  </View>
                )
              ) : null}
            </OrderCard>
          ))
        )
      ) : (
        <>
          {editing ? (
            <ProductForm draft={editing} onDone={() => setEditing(null)} />
          ) : (
            <Button
              label={t('seller.addProduct')}
              icon="add"
              variant="accent"
              onPress={() => setEditing(emptyDraft)}
            />
          )}
          {products.isPending ? (
            <AppText>{t('common.loading')}</AppText>
          ) : products.isError ? (
            <Button
              label={t('common.retry')}
              variant="secondary"
              onPress={() => void products.refetch()}
            />
          ) : products.data.length === 0 ? (
            <EmptyState icon="pricetags-outline" message={t('seller.noProducts')} />
          ) : (
            products.data.map((p: Product) => (
              <Card key={p.id}>
                <View style={styles.row}>
                  <View style={{ flex: 1, gap: 2 }}>
                    <AppText weight="600">{p.name}</AppText>
                    <AppText variant="caption" color={colors.textSecondary}>
                      {p.unit} · {rupees(Number(p.pricePaise), lang)} ·{' '}
                      {t(`dn.category.${p.category}` as never)}
                    </AppText>
                  </View>
                  <Badge
                    label={p.available ? t('seller.available') : t('seller.unavailable')}
                    tone={p.available ? 'success' : 'neutral'}
                  />
                  <Button
                    label={t('seller.edit')}
                    variant="secondary"
                    onPress={() =>
                      setEditing({
                        id: p.id,
                        version: Number(p.version),
                        name: p.name,
                        unit: p.unit,
                        category: p.category,
                        price: String(Number(p.pricePaise) / 100),
                        available: p.available,
                      })
                    }
                  />
                </View>
              </Card>
            ))
          )}
        </>
      )}
    </>
  );
}

/** Seller portal: its own sign-in entry; the dashboard opens only for an active seller record on the server. */
export default function SellerScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, retry: false });
  const profile = useQuery({
    queryKey: [...sellerKey, 'me'],
    queryFn: fetchSellerProfile,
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
          title={
            profile.data && profile.data !== 'not_a_seller'
              ? profile.data.shopName
              : t('seller.signInTitle')
          }
          back={{ fallback: '/more' }}
        />
        {me.isPending ? (
          <AppText>{t('common.loading')}</AppText>
        ) : !me.data ? (
          <SignInPanel title={t('seller.signInTitle')} />
        ) : profile.isPending ? (
          <AppText>{t('common.loading')}</AppText>
        ) : profile.isError ? (
          <Button
            label={t('common.retry')}
            variant="secondary"
            onPress={() => void profile.refetch()}
          />
        ) : profile.data === 'not_a_seller' ? (
          <Card>
            <AppText>{t('seller.notSeller')}</AppText>
          </Card>
        ) : (
          <Dashboard commission={Number(profile.data.commissionBasisPoints)} />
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
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexWrap: 'wrap' },
});
