import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { fetchMe, meKey, signOut } from '../../src/api/account';
import { apiConfigured } from '../../src/api/http';
import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { SignInPanel } from '../../src/components/SignInPanel';
import { colors } from '../../src/theme/tokens';

/** Resident sign-in. Web keeps the session in HttpOnly cookies; Android keeps it in the secure store. */
export default function SignInScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const me = useQuery({
    queryKey: meKey,
    queryFn: fetchMe,
    enabled: apiConfigured(),
    retry: false,
  });
  const leave = useMutation({
    mutationFn: signOut,
    onSettled: async () => {
      queryClient.setQueryData(meKey, null);
      // Drop every cached answer that belonged to the signed-in person.
      queryClient.removeQueries({ queryKey: ['session'] });
    },
  });

  return (
    <Screen>
      <PageHeader title={t('signIn.title')} back={{ fallback: '/more' }} />
      {!apiConfigured() ? (
        <Card>
          <AppText>{t('signIn.unavailable')}</AppText>
        </Card>
      ) : me.isPending ? (
        <Card>
          <AppText accessibilityLiveRegion="polite">{t('signIn.checking')}</AppText>
        </Card>
      ) : me.isError ? (
        <Card>
          <AppText accessibilityLiveRegion="polite">{t('signIn.error.unavailable')}</AppText>
          <Button label={t('signIn.retry')} variant="secondary" onPress={() => void me.refetch()} />
        </Card>
      ) : me.data ? (
        <Card>
          <Badge label={t('signIn.signedIn')} tone="success" icon="checkmark-circle" />
          <AppText variant="heading" accessibilityRole="header">
            {me.data.profile.displayName}
          </AppText>
          <AppText color={colors.textSecondary}>
            {t('signIn.since', { time: new Date(me.data.signedInAt).toLocaleString() })}
          </AppText>
          <Button
            label={t('signIn.signOut')}
            variant="secondary"
            icon="log-out-outline"
            disabled={leave.isPending}
            onPress={() => leave.mutate()}
          />
        </Card>
      ) : (
        <SignInPanel />
      )}
    </Screen>
  );
}
