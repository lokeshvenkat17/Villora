import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { AppText } from '../src/components/AppText';
import { Button } from '../src/components/Button';
import { colors, spacing } from '../src/theme/tokens';

/** Unknown route (for example a stale web link). Offers a way back instead of a blank screen. */
export default function NotFoundScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  return (
    <View
      style={{
        flex: 1,
        alignItems: 'center',
        justifyContent: 'center',
        gap: spacing.lg,
        padding: spacing.xl,
        backgroundColor: colors.background,
      }}
    >
      <AppText variant="title" accessibilityRole="header">
        {t('app.name')}
      </AppText>
      <AppText color={colors.textSecondary}>{t('community.empty')}</AppText>
      <Button label={t('nav.home')} icon="home" onPress={() => router.replace('/')} />
    </View>
  );
}
