import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import type { Post } from '../data/types';
import { formatDate } from '../i18n/format';
import { useLang } from '../i18n/useLang';
import { useDemo } from '../state/DemoStateProvider';
import { colors, radii, spacing } from '../theme/tokens';
import { AppText } from './AppText';
import { Badge } from './Badge';
import { Card } from './Card';
import { postIcons } from './categoryIcons';
import { Icon } from './Icon';
import { Touchable } from './Touchable';

export function PostCard({ post }: { post: Post }) {
  const { t } = useTranslation();
  const lang = useLang();
  const { state, actions } = useDemo();

  // The reaction is simulated: it is stored on this device and added to the sample count.
  const reacted = state.reactions.includes(post.id);
  const helpful = post.helpfulCount + (reacted ? 1 : 0);

  return (
    <Card>
      <View style={styles.author}>
        <View
          style={styles.avatar}
          accessibilityElementsHidden
          importantForAccessibility="no-hide-descendants"
        >
          <AppText variant="label" weight="700" color={colors.primary}>
            {post.authorName.slice(0, 1)}
          </AppText>
        </View>
        <View style={{ flex: 1 }}>
          <AppText variant="label" weight="600">
            {post.authorName}
          </AppText>
          <AppText variant="caption" color={colors.textSecondary}>
            {`${t('post.sampleResident')} · ${formatDate(post.postedAt, lang)}`}
          </AppText>
        </View>
      </View>

      <View style={styles.badges}>
        <Badge label={t(`post.category.${post.category}`)} icon={postIcons[post.category]} />
        <Badge label={t(`languages.${post.language}`)} tone="info" icon="language" />
      </View>

      {/* Shown exactly as written, in the author's language. Never translated. */}
      <AppText lang={post.language}>{post.body}</AppText>

      <View style={styles.footer}>
        <Touchable
          onPress={() => actions.toggleReaction(post.id)}
          label={t('post.helpfulCount', { n: helpful })}
          state={{ selected: reacted }}
          style={{ borderRadius: radii.pill }}
        >
          <View style={[styles.reaction, reacted && styles.reactionOn]}>
            <Icon
              name={reacted ? 'thumbs-up' : 'thumbs-up-outline'}
              size={18}
              color={reacted ? colors.onPrimary : colors.primary}
            />
            <AppText
              variant="label"
              weight="600"
              color={reacted ? colors.onPrimary : colors.primary}
            >
              {t('post.helpfulCount', { n: helpful })}
            </AppText>
          </View>
        </Touchable>
        <View style={styles.comments}>
          <Icon name="chatbubble-outline" size={18} color={colors.textSecondary} />
          <AppText variant="label" color={colors.textSecondary}>
            {t('post.comments', { n: post.commentCount })}
          </AppText>
        </View>
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  author: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  avatar: {
    width: 40,
    height: 40,
    borderRadius: 20,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.primarySoft,
  },
  badges: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  footer: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.md,
    marginTop: spacing.xs,
  },
  reaction: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
    minHeight: 44,
    paddingHorizontal: spacing.lg,
    borderRadius: radii.pill,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
  reactionOn: { backgroundColor: colors.primary, borderColor: colors.primary },
  comments: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs + 2 },
});
