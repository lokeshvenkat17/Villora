import Constants from 'expo-constants';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { useApiStatus } from '../../src/api/useApiStatus';
import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Card } from '../../src/components/Card';
import { Icon } from '../../src/components/Icon';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { colors, spacing } from '../../src/theme/tokens';

const SIMULATED = ['signIn', 'content', 'interactions', 'notifications'] as const;

/**
 * Says plainly what is simulated and what (if anything) is real. The only real server check is the API
 * health endpoints, which exist today. The app does not depend on the result.
 */
export default function AboutScreen() {
  const { t } = useTranslation();
  const api = useApiStatus();
  const config = Constants.expoConfig;
  const profile = typeof config?.extra?.buildProfile === 'string' ? config.extra.buildProfile : '';

  return (
    <Screen>
      <PageHeader title={t('about.title')} back={{ fallback: '/more' }} />

      <Card>
        <AppText>{t('about.intro')}</AppText>
        <AppText color={colors.textSecondary}>{t('about.local')}</AppText>
      </Card>

      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('about.simulatedTitle')}
        </AppText>
        {SIMULATED.map((key) => (
          <View key={key} style={styles.row}>
            <Icon name="flask-outline" size={18} color={colors.accentText} />
            <AppText style={{ flex: 1 }}>{t(`about.simulated.${key}`)}</AppText>
          </View>
        ))}
      </Card>

      <Card>
        <AppText variant="heading" accessibilityRole="header">
          {t('about.serverTitle')}
        </AppText>
        <View accessibilityLiveRegion="polite" style={{ gap: spacing.sm }}>
          {api.state === 'not-configured' ? <AppText>{t('about.notConfigured')}</AppText> : null}
          {api.state === 'checking' ? <AppText>{t('about.checking')}</AppText> : null}
          {api.state === 'offline' ? <AppText>{t('about.apiOffline')}</AppText> : null}
          {api.state === 'online' ? (
            <>
              <Badge label={t('about.apiOnline')} tone="success" icon="checkmark-circle" />
              <Badge
                label={api.databaseReady ? t('about.dbReady') : t('about.dbNotReady')}
                tone={api.databaseReady ? 'success' : 'neutral'}
              />
            </>
          ) : null}
        </View>
      </Card>

      <AppText variant="caption" color={colors.textSecondary}>
        {t('about.version', { version: config?.version ?? '', profile })}
      </AppText>
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
