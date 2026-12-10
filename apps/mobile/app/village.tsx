import { useLocalSearchParams, useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { AppText } from '../src/components/AppText';
import { Badge } from '../src/components/Badge';
import { Button } from '../src/components/Button';
import { Card } from '../src/components/Card';
import { LanguageSwitcher } from '../src/components/LanguageSwitcher';
import { CardGrid } from '../src/components/Layout';
import { PageHeader } from '../src/components/Sections';
import { useContent } from '../src/data/ContentProvider';
import type { Village } from '../src/data/types';
import { useLocalizer } from '../src/i18n/useLang';
import { useDemo } from '../src/state/DemoStateProvider';
import { contentMaxWidth, useBreakpoint } from '../src/theme/breakpoints';
import { colors, spacing } from '../src/theme/tokens';

function VillageCard({
  village,
  selected,
  onSelect,
}: {
  village: Village;
  selected: boolean;
  onSelect: () => void;
}) {
  const { t } = useTranslation();
  const localize = useLocalizer();
  const name = localize(village.name);
  const hierarchy = [village.subdistrict, village.district, village.state]
    .map((p) => localize(p).text)
    .join(' · ');
  const description = localize(village.description);

  return (
    <Card
      onPress={onSelect}
      label={t('village.select', { name: name.text })}
      stripe={selected ? colors.primary : undefined}
    >
      <View style={styles.badges}>
        <Badge label={t('demo.fictionalVillage')} tone="demo" icon="flask" />
        {selected ? (
          <Badge label={t('village.selected')} tone="success" icon="checkmark-circle" />
        ) : null}
      </View>
      <AppText variant="title" lang={name.lang}>
        {name.text}
      </AppText>
      <AppText variant="label" color={colors.textSecondary}>
        {hierarchy}
      </AppText>
      <AppText lang={description.lang}>{description.text}</AppText>
    </Card>
  );
}

/**
 * Village choice. Used for first-time onboarding and, with `?mode=switch`, for switching later. The choice
 * only changes what the demo shows; it is a display preference and grants nothing.
 */
export default function VillageScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { mode } = useLocalSearchParams<{ mode?: string }>();
  const switching = mode === 'switch';
  const content = useContent();
  const { state, actions } = useDemo();
  const bp = useBreakpoint();
  const insets = useSafeAreaInsets();

  const choose = (villageId: string) => {
    if (switching) {
      actions.selectVillage(villageId);
    } else {
      actions.completeOnboarding(villageId);
    }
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

        <CardGrid>
          {content.villages().map((village) => (
            <VillageCard
              key={village.id}
              village={village}
              selected={switching && state.villageId === village.id}
              onSelect={() => choose(village.id)}
            />
          ))}
        </CardGrid>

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

const styles = StyleSheet.create({
  badges: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
