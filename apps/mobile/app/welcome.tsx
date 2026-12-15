import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { AppText } from '../src/components/AppText';
import { Badge } from '../src/components/Badge';
import { Button } from '../src/components/Button';
import { BrandMark } from '../src/components/Header';
import { Icon, type IconName } from '../src/components/Icon';
import { LanguageSwitcher } from '../src/components/LanguageSwitcher';
import { useBreakpoint } from '../src/theme/breakpoints';
import { colors, radii, spacing } from '../src/theme/tokens';

function Feature({ icon, text }: { icon: IconName; text: string }) {
  return (
    <View style={styles.feature}>
      <View style={styles.featureIcon}>
        <Icon name={icon} size={20} color={colors.deepGreen} />
      </View>
      <AppText color={colors.onPrimary} style={{ flexShrink: 1 }}>
        {text}
      </AppText>
    </View>
  );
}

/** First screen: branding, language and the preview label. Signing in is optional until ordering. */
export default function WelcomeScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const bp = useBreakpoint();
  const insets = useSafeAreaInsets();
  const wide = bp === 'wide';

  return (
    <View style={[styles.root, { flexDirection: wide ? 'row' : 'column' }]}>
      <View
        style={[
          styles.hero,
          wide
            ? styles.heroWide
            : { paddingTop: insets.top + spacing.xl, paddingBottom: spacing.xl },
        ]}
      >
        <View style={styles.heroInner}>
          <BrandMark size={wide ? 88 : 64} />
          <AppText variant="display" color={colors.onPrimary}>
            {t('app.name')}
          </AppText>
          <AppText variant="heading" weight="400" color={colors.onPrimary}>
            {t('app.tagline')}
          </AppText>
          {wide ? (
            <View style={{ gap: spacing.md, marginTop: spacing.xl }}>
              <Feature icon="basket" text={t('home.tile.dailyNeeds')} />
              <Feature icon="megaphone" text={t('home.importantNotices')} />
              <Feature icon="calendar" text={t('home.upcomingEvents')} />
              <Feature icon="chatbubbles" text={t('home.fromCommunity')} />
            </View>
          ) : null}
        </View>
      </View>

      <ScrollView
        style={styles.panel}
        contentContainerStyle={[styles.panelContent, { paddingBottom: insets.bottom + spacing.xl }]}
      >
        <View style={styles.form}>
          <Badge label={t('preview.badge')} tone="info" icon="flask-outline" />
          <AppText variant="title" accessibilityRole="header">
            {t('welcome.title')}
          </AppText>
          <AppText color={colors.textSecondary}>{t('welcome.subtitle')}</AppText>

          <View style={{ gap: spacing.sm }}>
            <AppText variant="label" weight="600">
              {t('welcome.languagePrompt')}
            </AppText>
            <LanguageSwitcher />
          </View>

          <Button
            label={t('welcome.start')}
            icon="arrow-forward"
            variant="accent"
            fullWidth
            onPress={() => router.push('/village')}
          />

          <View style={styles.notes}>
            <AppText variant="caption" color={colors.textSecondary}>
              {t('welcome.noSignIn')}
            </AppText>
            <AppText variant="caption" color={colors.textSecondary}>
              {t('welcome.notReal')}
            </AppText>
          </View>
        </View>
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: colors.background },
  hero: { backgroundColor: colors.deepGreen, paddingHorizontal: spacing.xl },
  heroWide: { flex: 1, justifyContent: 'center', paddingHorizontal: 64 },
  heroInner: { gap: spacing.md, maxWidth: 480 },
  panel: { flex: 1 },
  panelContent: { flexGrow: 1, justifyContent: 'center', padding: spacing.xl },
  form: { width: '100%', maxWidth: 480, alignSelf: 'center', gap: spacing.xl },
  notes: { gap: spacing.sm },
  feature: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  featureIcon: {
    width: 36,
    height: 36,
    borderRadius: radii.md,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.accent,
  },
});
