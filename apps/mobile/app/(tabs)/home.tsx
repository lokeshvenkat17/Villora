import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AnnouncementCard } from '../../src/components/AnnouncementCard';
import { AppText } from '../../src/components/AppText';
import { Badge } from '../../src/components/Badge';
import { directoryIcons } from '../../src/components/categoryIcons';
import { EventCard } from '../../src/components/EventCard';
import { Icon } from '../../src/components/Icon';
import { Screen, TwoColumn } from '../../src/components/Layout';
import { PostCard } from '../../src/components/PostCard';
import { EmptyState, SectionHeader } from '../../src/components/Sections';
import { Touchable } from '../../src/components/Touchable';
import { useContent } from '../../src/data/ContentProvider';
import { isActive } from '../../src/data/source';
import { DIRECTORY_CATEGORIES } from '../../src/data/types';
import { useLocalizer } from '../../src/i18n/useLang';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { colors, radii, spacing } from '../../src/theme/tokens';

const MAX_NOTICES = 2;
const MAX_EVENTS = 3;
const MAX_POSTS = 3;

/**
 * "What is happening in my village" in one screen: urgent notices and upcoming events come first, then
 * local information, then a short community preview (steering: community information takes priority).
 */
export default function HomeScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const content = useContent();
  const village = useSelectedVillage();
  const localize = useLocalizer();
  if (!village) return null;

  const name = localize(village.name);
  const hierarchy = [village.subdistrict, village.district]
    .map((p) => localize(p).text)
    .join(' · ');
  const notices = content
    .announcements(village.id)
    .filter((a) => a.priority === 'important' && isActive(a, content.now))
    .slice(0, MAX_NOTICES);
  const events = content.events(village.id).slice(0, MAX_EVENTS);
  const posts = content.posts(village.id).slice(0, MAX_POSTS);

  const main = (
    <>
      <View style={{ gap: spacing.md }}>
        <SectionHeader
          title={t('home.importantNotices')}
          actionLabel={t('home.seeAll')}
          onAction={() => router.push('/announcements')}
        />
        {notices.length === 0 ? (
          <EmptyState icon="checkmark-circle-outline" message={t('home.nothingImportant')} />
        ) : (
          notices.map((a) => <AnnouncementCard key={a.id} announcement={a} />)
        )}
      </View>

      <View style={{ gap: spacing.md }}>
        <SectionHeader
          title={t('home.fromCommunity')}
          actionLabel={t('home.seeAll')}
          onAction={() => router.push('/community')}
        />
        {posts.map((p) => (
          <PostCard key={p.id} post={p} />
        ))}
      </View>
    </>
  );

  const side = (
    <>
      <View style={{ gap: spacing.md }}>
        <SectionHeader
          title={t('home.upcomingEvents')}
          actionLabel={t('home.seeAll')}
          onAction={() => router.push('/events')}
        />
        {events.length === 0 ? (
          <EmptyState icon="calendar-outline" message={t('home.noEvents')} />
        ) : (
          events.map((e) => <EventCard key={e.id} event={e} />)
        )}
      </View>

      <View style={{ gap: spacing.md }}>
        <SectionHeader
          title={t('home.villageInfo')}
          actionLabel={t('home.seeAll')}
          onAction={() => router.push('/directory')}
        />
        <View style={styles.tiles}>
          {DIRECTORY_CATEGORIES.map((category) => (
            <View key={category} style={styles.tileCell}>
              <Touchable
                onPress={() => router.push({ pathname: '/directory', params: { category } })}
                label={t(`directory.category.${category}`)}
                style={{ borderRadius: radii.lg }}
              >
                <View style={styles.tile}>
                  <Icon name={directoryIcons[category]} size={26} color={colors.primary} />
                  <AppText variant="label" weight="600" style={{ textAlign: 'center' }}>
                    {t(`directory.category.${category}`)}
                  </AppText>
                </View>
              </Touchable>
            </View>
          ))}
        </View>
      </View>
    </>
  );

  return (
    <Screen>
      <View style={styles.hero}>
        <Badge label={t('demo.fictionalVillage')} tone="demo" icon="flask" />
        <AppText variant="display" color={colors.onPrimary} lang={name.lang}>
          {name.text}
        </AppText>
        <AppText variant="label" color={colors.onPrimary}>
          {hierarchy}
        </AppText>
      </View>
      <TwoColumn main={main} side={side} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  hero: {
    gap: spacing.sm,
    padding: spacing.xl,
    borderRadius: radii.xl,
    backgroundColor: colors.primary,
    borderBottomRightRadius: 56,
  },
  tiles: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  tileCell: { width: '47%', flexGrow: 1 },
  tile: {
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.sm,
    minHeight: 96,
    padding: spacing.md,
    borderRadius: radii.lg,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
});
