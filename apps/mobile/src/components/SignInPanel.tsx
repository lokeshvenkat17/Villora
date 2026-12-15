import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, TextInput, View } from 'react-native';
import { meKey, startChallenge, verifyAndSignIn, type SignInError } from '../api/account';
import { colors, fontSizes, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Button } from './Button';
import { Card } from './Card';

/**
 * Phone and code sign-in, shared by residents, sellers and delivery partners. Which dashboard opens afterwards is
 * decided by the server's seller/agent records, never by which screen was used.
 */
export function SignInPanel({ title }: { title?: string }) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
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
      // Everything that depends on who is signed in is refetched.
      await queryClient.invalidateQueries({ queryKey: ['session'] });
      await queryClient.invalidateQueries({ queryKey: meKey });
    },
  });

  return (
    <Card>
      {title ? (
        <AppText variant="heading" accessibilityRole="header">
          {title}
        </AppText>
      ) : null}
      <Badge label={t('signIn.previewBadge')} tone="info" icon="flask-outline" />
      <AppText>{t('signIn.notice')}</AppText>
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
          <AppText accessibilityLiveRegion="polite">{t('signIn.codeSent')}</AppText>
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
  );
}

export const inputStyle = {
  borderWidth: 1,
  borderColor: colors.border,
  borderRadius: radii.md,
  paddingHorizontal: spacing.md,
  paddingVertical: spacing.sm,
  fontSize: fontSizes.body,
  color: colors.textPrimary,
  backgroundColor: colors.surface,
  minHeight: 48,
} as const;

const styles = StyleSheet.create({
  input: inputStyle,
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
