import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, TextInput, View } from 'react-native';

import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { Button } from '../../src/components/Button';
import { Card } from '../../src/components/Card';
import { Chip } from '../../src/components/Chip';
import { Icon } from '../../src/components/Icon';
import { Row, Screen } from '../../src/components/Layout';
import { Touchable } from '../../src/components/Touchable';
import { postIcons } from '../../src/components/categoryIcons';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { POST_CATEGORIES, type PostCategory } from '../../src/data/types';
import { formatDate } from '../../src/i18n/format';
import { LANGUAGES, type Lang } from '../../src/i18n/languages';
import { useLang, useLocalizer } from '../../src/i18n/useLang';
import { useDemo } from '../../src/state/DemoStateProvider';
import { MAX_DRAFT_LENGTH, isDraftBodyValid } from '../../src/state/demoState';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, fontSizes, lineHeightFactor, radii, spacing } from '../../src/theme/tokens';

type Feedback = 'saved' | 'empty' | 'tooLong' | null;

/**
 * Draft composer. It deliberately cannot publish: in the preview only approved contributors publish, and the
 * demo has no server. Drafts are kept on this device (the offline-draft idea, not a publish flow).
 */
export default function CreateScreen() {
  const { t } = useTranslation();
  const interfaceLang = useLang();
  const localize = useLocalizer();
  const village = useSelectedVillage();
  const { state, actions } = useDemo();
  const [category, setCategory] = useState<PostCategory>('discussion');
  const [language, setLanguage] = useState<Lang>(interfaceLang);
  const [body, setBody] = useState('');
  const [feedback, setFeedback] = useState<Feedback>(null);
  if (!village) return null;

  const villageName = localize(village.name);
  const drafts = state.drafts.filter((d) => d.villageId === village.id);

  const save = () => {
    const check = isDraftBodyValid(body);
    if (check !== 'ok') {
      setFeedback(check);
      return;
    }
    actions.saveDraft({ villageId: village.id, category, language, body });
    setBody('');
    setFeedback('saved');
  };

  const feedbackText =
    feedback === 'saved'
      ? t('create.draftSaved')
      : feedback === 'empty'
        ? t('create.emptyBody')
        : feedback === 'tooLong'
          ? t('create.tooLong')
          : null;

  return (
    <Screen>
      <PageHeader title={t('create.title')} />

      <Card>
        <View style={styles.context}>
          <Icon name="location" size={18} color={colors.primary} />
          <AppText variant="label" weight="600" color={colors.primary} lang={villageName.lang}>
            {t('create.postingTo', { village: villageName.text })}
          </AppText>
        </View>
        <View style={styles.note}>
          <Icon name="information-circle-outline" size={16} color={colors.accentText} />
          <AppText variant="caption" color={colors.accentText} style={{ flexShrink: 1 }}>
            {t('create.previewRule')}
          </AppText>
        </View>
      </Card>

      <Card>
        <AppText variant="label" weight="600">
          {t('create.category')}
        </AppText>
        <View accessibilityRole="radiogroup" accessibilityLabel={t('create.category')}>
          <Row>
            {POST_CATEGORIES.map((c) => (
              <Chip
                key={c}
                label={t(`post.category.${c}`)}
                selected={category === c}
                onPress={() => setCategory(c)}
              />
            ))}
          </Row>
        </View>

        <AppText variant="label" weight="600">
          {t('create.postLanguage')}
        </AppText>
        <View accessibilityRole="radiogroup" accessibilityLabel={t('create.postLanguage')}>
          <Row>
            {LANGUAGES.map((l) => (
              <Chip
                key={l}
                lang={l}
                label={t(`languages.${l}`)}
                selected={language === l}
                onPress={() => setLanguage(l)}
              />
            ))}
          </Row>
        </View>

        <AppText variant="label" weight="600">
          {t('create.bodyLabel')}
        </AppText>
        <TextInput
          value={body}
          onChangeText={(text) => {
            setBody(text);
            setFeedback(null);
          }}
          accessibilityLabel={t('create.bodyLabel')}
          placeholder={t('create.bodyPlaceholder')}
          placeholderTextColor={colors.textSecondary}
          multiline
          maxLength={MAX_DRAFT_LENGTH + 200}
          style={[
            styles.input,
            {
              fontSize: fontSizes.body,
              lineHeight: Math.round(fontSizes.body * lineHeightFactor[language]),
            },
          ]}
        />

        <View accessibilityLiveRegion="polite">
          {feedbackText ? (
            <AppText
              variant="label"
              weight="600"
              color={feedback === 'saved' ? colors.primary : colors.danger}
            >
              {feedbackText}
            </AppText>
          ) : null}
        </View>

        <Button label={t('create.saveDraft')} icon="save-outline" onPress={save} />
      </Card>

      <View style={{ gap: spacing.md }}>
        <AppText variant="heading" accessibilityRole="header">
          {t('create.drafts')}
        </AppText>
        {drafts.length === 0 ? (
          <EmptyState icon="document-outline" message={t('create.noDrafts')} />
        ) : (
          drafts.map((draft) => (
            <Card key={draft.id}>
              <View style={styles.draftHead}>
                <Badge label={t('create.draftStatus')} tone="demo" />
                <Badge
                  label={t(`post.category.${draft.category}`)}
                  icon={postIcons[draft.category]}
                />
                <AppText variant="caption" color={colors.textSecondary}>
                  {formatDate(draft.createdAt, interfaceLang)}
                </AppText>
              </View>
              <AppText lang={draft.language}>{draft.body}</AppText>
              <Touchable
                onPress={() => actions.deleteDraft(draft.id)}
                label={`${t('create.delete')}: ${draft.body.slice(0, 40)}`}
              >
                <View style={styles.delete}>
                  <Icon name="trash-outline" size={18} color={colors.danger} />
                  <AppText variant="label" weight="600" color={colors.danger}>
                    {t('create.delete')}
                  </AppText>
                </View>
              </Touchable>
            </Card>
          ))
        )}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  context: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  note: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  input: {
    minHeight: 140,
    padding: spacing.md,
    textAlignVertical: 'top',
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radii.md,
    backgroundColor: colors.background,
    color: colors.textPrimary,
  },
  draftHead: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  delete: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 44 },
});
