import { useLocalSearchParams, useRouter } from 'expo-router';
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ScrollView, TextInput, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useMandals, useVillagesOf, type VillageSummary } from '../src/api/villora';
import { AppText } from '../src/components/AppText';
import { Badge } from '../src/components/Badge';
import { Button } from '../src/components/Button';
import { Card } from '../src/components/Card';
import { CardGrid } from '../src/components/Layout';
import { LanguageSwitcher } from '../src/components/LanguageSwitcher';
import { EmptyState, PageHeader } from '../src/components/Sections';
import { inputStyle } from '../src/components/SignInPanel';
import { useDemo } from '../src/state/DemoStateProvider';
import { contentMaxWidth, useBreakpoint } from '../src/theme/breakpoints';
import { colors, spacing } from '../src/theme/tokens';

function nameOf(place: { displayName: string }): string {
  return place.displayName;
}

/**
 * Village choice from the published LGD reference: first the mandal, then a revenue village in it. Repeated names
 * are told apart by their LGD code. The choice only sets what the app shows; it grants nothing.
 */
export default function VillageScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { mode } = useLocalSearchParams<{ mode?: string }>();
  const switching = mode === 'switch';
  const { state, actions } = useDemo();
  const bp = useBreakpoint();
  const insets = useSafeAreaInsets();
  const mandals = useMandals();
  const [mandalId, setMandalId] = useState<string | null>(null);
  const [filter, setFilter] = useState('');
  const villages = useVillagesOf(mandalId);
  const mandal = mandals.data?.find((m) => m.id === mandalId);

  const shown = useMemo(() => {
    const q = filter.trim().toLowerCase();
    const all = villages.data ?? [];
    return q
      ? all.filter(
          (v) =>
            v.displayName.toLowerCase().includes(q) || v.officialName.toLowerCase().includes(q),
        )
      : all;
  }, [villages.data, filter]);

  // Two villages with the same name in a mandal are distinguished by their official code.
  const repeated = useMemo(() => {
    const counts = new Map<string, number>();
    for (const v of villages.data ?? [])
      counts.set(v.officialName, (counts.get(v.officialName) ?? 0) + 1);
    return counts;
  }, [villages.data]);

  const choose = (village: VillageSummary) => {
    if (switching) actions.selectVillage(village.id);
    else actions.completeOnboarding(village.id);
    router.replace('/home');
  };

  return (
    <ScrollView
      style={{ flex: 1, backgroundColor: colors.background }}
      contentContainerStyle={{ flexGrow: 1, paddingTop: insets.top, paddingBottom: insets.bottom }}
    >
      <View
        style={{
          width: '100%',
          maxWidth: contentMaxWidth(bp),
          alignSelf: 'center',
          padding: bp === 'compact' ? spacing.lg : spacing.xl,
          gap: spacing.xl,
        }}
      >
        <PageHeader title={t(switching ? 'village.titleSwitch' : 'village.title')} />
        <AppText color={colors.textSecondary}>{t('village.subtitle')}</AppText>

        {mandalId === null ? (
          <View style={{ gap: spacing.md }}>
            <AppText variant="heading" accessibilityRole="header">
              {t('village.chooseMandal')}
            </AppText>
            {mandals.isPending ? (
              <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
            ) : mandals.isError ? (
              <Card>
                <AppText>{t('village.loadError')}</AppText>
                <Button
                  label={t('common.retry')}
                  variant="secondary"
                  onPress={() => void mandals.refetch()}
                />
              </Card>
            ) : (
              <CardGrid>
                {mandals.data.map((m) => (
                  <Card
                    key={m.id}
                    onPress={() => setMandalId(m.id)}
                    label={`${nameOf(m)}, ${t('village.mandalOf', { district: nameOf(m.district) })}`}
                  >
                    <AppText variant="title" lang={m.nameLanguage === 'te' ? 'te' : 'en'}>
                      {nameOf(m)}
                    </AppText>
                    <AppText variant="label" color={colors.textSecondary}>
                      {t('village.mandalOf', { district: nameOf(m.district) })}
                    </AppText>
                  </Card>
                ))}
              </CardGrid>
            )}
          </View>
        ) : (
          <View style={{ gap: spacing.md }}>
            <AppText variant="heading" accessibilityRole="header">
              {t('village.chooseVillage', { mandal: mandal ? nameOf(mandal) : '' })}
            </AppText>
            <Button
              label={t('village.changeMandal')}
              variant="secondary"
              icon="arrow-back"
              onPress={() => {
                setMandalId(null);
                setFilter('');
              }}
            />
            <TextInput
              value={filter}
              onChangeText={setFilter}
              accessibilityLabel={t('village.filter')}
              placeholder={t('village.filter')}
              placeholderTextColor={colors.textSecondary}
              style={inputStyle}
            />
            {villages.isPending ? (
              <AppText accessibilityLiveRegion="polite">{t('common.loading')}</AppText>
            ) : villages.isError ? (
              <Card>
                <AppText>{t('village.loadError')}</AppText>
                <Button
                  label={t('common.retry')}
                  variant="secondary"
                  onPress={() => void villages.refetch()}
                />
              </Card>
            ) : shown.length === 0 ? (
              <EmptyState icon="search-outline" message={t('village.noMatch')} />
            ) : (
              <CardGrid>
                {shown.map((v) => {
                  const selected = switching && state.villageId === v.id;
                  const label =
                    (repeated.get(v.officialName) ?? 0) > 1
                      ? `${v.displayName} (LGD ${v.officialCode})`
                      : v.displayName;
                  return (
                    <Card
                      key={v.id}
                      onPress={() => choose(v)}
                      label={t('village.select', { name: label })}
                      stripe={selected ? colors.primary : undefined}
                    >
                      {selected ? (
                        <Badge
                          label={t('village.selected')}
                          tone="success"
                          icon="checkmark-circle"
                        />
                      ) : null}
                      <AppText variant="heading" lang={v.nameLanguage === 'te' ? 'te' : 'en'}>
                        {label}
                      </AppText>
                      <AppText variant="caption" color={colors.textSecondary}>
                        {v.subdistrict.displayName} · {v.district.displayName}
                      </AppText>
                    </Card>
                  );
                })}
              </CardGrid>
            )}
          </View>
        )}

        <AppText variant="caption" color={colors.textSecondary}>
          {t('village.contextNote')}
        </AppText>
        {!switching ? <LanguageSwitcher /> : null}
        {switching ? (
          <Button
            label={t('village.cancel')}
            variant="secondary"
            onPress={() => (router.canGoBack() ? router.back() : router.replace('/home'))}
          />
        ) : null}
      </View>
    </ScrollView>
  );
}
