import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, TextInput, View } from 'react-native';
import {
  fetchMe,
  sessionPartition,
  signOut,
  startChallenge,
  verifyAndSignIn,
  webSessionAvailable,
  type SignInError,
} from '../../src/api/webSession';
import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Screen } from '../../src/components/Layout';
import { PageHeader } from '../../src/components/Sections';
import { colors, fontSizes, radii, spacing } from '../../src/theme/tokens';

/**
 * Connected sign-in (task 2). Uses the API's local fake provider: no SMS is sent and the number is not verified.
 * Session keys live in HttpOnly cookies; this screen never sees them.
 */
export default function SignInScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const available = webSessionAvailable();
  const meKey = ['session', sessionPartition(), 'me'];
  const me = useQuery({ queryKey: meKey, queryFn: fetchMe, enabled: available, retry: false });

  const [phone, setPhone] = useState('');
  const [code, setCode] = useState('');
  const [challengeId, setChallengeId] = useState<string | null>(null);
  const [error, setError] = useState<SignInError | null>(null);

  const start = useMutation({
    mutationFn: () => startChallenge(phone),
    onSuccess: (result) => {
      if ('error' in result) setError(result.error);
      else {
        setError(null);
        setChallengeId(result.challengeId);
      }
    },
  });

  const verify = useMutation({
    mutationFn: () => verifyAndSignIn(challengeId ?? '', code),
    onSuccess: async (result) => {
      if ('error' in result) {
        setError(result.error);
        return;
      }
      setError(null);
      setChallengeId(null);
      setCode('');
      await queryClient.invalidateQueries({ queryKey: meKey });
    },
  });

  const leave = useMutation({
    mutationFn: signOut,
    onSettled: () => queryClient.setQueryData(meKey, null),
  });

  return (
    <Screen>
      <PageHeader title={t('signIn.title')} back={{ fallback: '/more' }} />
      <Card>
        <Badge label={t('signIn.previewBadge')} tone="demo" icon="flask-outline" />
        <AppText>{t('signIn.notice')}</AppText>
      </Card>

      {!available ? (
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
        <Card>
          {challengeId === null ? (
            <>
              <AppText variant="label" weight="600">
                {t('signIn.phoneLabel')}
              </AppText>
              <TextInput
                value={phone}
                onChangeText={(text) => {
                  setPhone(text);
                  setError(null);
                }}
                accessibilityLabel={t('signIn.phoneLabel')}
                placeholder="98765 43210"
                placeholderTextColor={colors.textSecondary}
                keyboardType="phone-pad"
                autoComplete="tel"
                maxLength={20}
                style={styles.input}
              />
              <Button
                label={t('signIn.sendCode')}
                icon="arrow-forward"
                disabled={start.isPending || phone.trim().length === 0}
                onPress={() => start.mutate()}
              />
            </>
          ) : (
            <>
              <AppText>{t('signIn.codeSent')}</AppText>
              <AppText variant="label" weight="600">
                {t('signIn.codeLabel')}
              </AppText>
              <TextInput
                value={code}
                onChangeText={(text) => {
                  setCode(text);
                  setError(null);
                }}
                accessibilityLabel={t('signIn.codeLabel')}
                keyboardType="number-pad"
                autoComplete="one-time-code"
                maxLength={8}
                style={styles.input}
              />
              <View style={styles.actions}>
                <Button
                  label={t('signIn.verify')}
                  icon="checkmark"
                  disabled={verify.isPending || code.trim().length === 0}
                  onPress={() => verify.mutate()}
                />
                <Button
                  label={t('signIn.changeNumber')}
                  variant="secondary"
                  onPress={() => {
                    setChallengeId(null);
                    setCode('');
                    setError(null);
                  }}
                />
              </View>
            </>
          )}
          {error ? (
            <AppText color={colors.danger} accessibilityLiveRegion="assertive">
              {t(`signIn.error.${error}`)}
            </AppText>
          ) : null}
        </Card>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  input: {
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radii.md,
    paddingHorizontal: spacing.md,
    paddingVertical: spacing.sm,
    fontSize: fontSizes.body,
    color: colors.textPrimary,
    backgroundColor: colors.surface,
    minHeight: 48,
  },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
