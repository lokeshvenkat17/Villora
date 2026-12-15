import { useRouter, type Href } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';
import { AnnouncementCard } from '../../src/components/AnnouncementCard';
import { AppText } from '../../src/components/AppText';
import { Button } from '../../src/components/Button';
import { EventCard } from '../../src/components/EventCard';
import { Icon, type IconName } from '../../src/components/Icon';
import { Screen, TwoColumn } from '../../src/components/Layout';
import { EmptyState, SectionHeader } from '../../src/components/Sections';
import { Touchable } from '../../src/components/Touchable';
import { useContent } from '../../src/data/ContentProvider';
import { isActive } from '../../src/data/source';
import { useLocalizer } from '../../src/i18n/useLang';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';
import { useBreakpoint } from '../../src/theme/breakpoints';
import { colors, radii, spacing } from '../../src/theme/tokens';

type Tile = { key: string; icon: IconName; href: Href; fg: string; bg: string };

// Colour families come from tokens and are contrast-tested; each tile also has a text label.
const TILES: Tile[] = [
  { key: 'dailyNeeds', icon: 'basket', href: '/daily-needs', fg: colors.gold, bg: colors.goldSoft },
  {
    key: 'announcements',
    icon: 'megaphone',
    href: '/announcements',
    fg: colors.infoText,
    bg: colors.infoSoft,
  },
  {
    key: 'events',
    icon: 'calendar',
    href: '/events',
    fg: colors.accentText,
    bg: colors.accentSoft,
  },
  {
    key: 'community',
    icon: 'chatbubbles',
    href: '/community',
    fg: colors.primary,
    bg: colors.primarySoft,
  },
  {
    key: 'localInfo',
    icon: 'information-circle',
    href: '/directory',
    fg: colors.purple,
    bg: colors.purpleSoft,
  },
  { key: 'contacts', icon: 'call', href: '/directory', fg: colors.primary, bg: colors.primarySoft },
  { key: 'orders', icon: 'receipt', href: '/orders', fg: colors.infoText, bg: colors.infoSoft },
];

const MAX_NOTICES = 3;
const MAX_EVENTS = 3;

/**
 * Home: the selected village, a short banner, colourful quick actions (Daily Needs first), then the latest
 * notices and upcoming events. Sections without server content show honest empty states.
 */
export default function HomeScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const content = useContent();
  const village = useSelectedVillage();
  const localize = useLocalizer();
  const bp = useBreakpoint();
  if (!village) return null;

  const name = localize(village.name);
  const hierarchy = [village.subdistrict, village.district]
    .map((p) => localize(p).text)
    .join(' · ');
  const notices = content
    .announcements(village.id)
    .filter((a) => isActive(a, content.now))
    .slice(0, MAX_NOTICES);
  const events = content.events(village.id).slice(0, MAX_EVENTS);
  // Three per row on phones so long labels (and Telugu) wrap instead of being cut off.
  const columns = bp === 'compact' ? 3 : 7;

  return (
    <Screen>
      <View style={styles.banner}>
        <View style={{ flex: 1, gap: spacing.xs }}>
          <AppText variant="caption" color={colors.onPrimary} weight="600">
            {name.text} · {hierarchy}
          </AppText>
          <AppText variant="title" color={colors.onPrimary}>
            {t('home.bannerTitle')}
          </AppText>
          <AppText variant="label" color={colors.onPrimary}>
            {t('home.bannerSubtitle')}
          </AppText>
        </View>
        <View
          style={styles.bannerArt}
          accessibilityElementsHidden
          importantForAccessibility="no-hide-descendants"
        >
          <Icon name="home" size={36} color={colors.accent} />
          <Icon name="leaf" size={24} color={colors.onPrimary} />
        </View>
      </View>

      <View style={{ gap: spacing.md }}>
        <SectionHeader title={t('home.quickActions')} />
        <View style={styles.tiles}>
          {TILES.map((tile) => (
            <View key={tile.key} style={{ width: `${100 / columns - 2}%` as const, minWidth: 76 }}>
              <Touchable
                onPress={() => router.push(tile.href)}
                label={t(`home.tile.${tile.key}` as never)}
                style={{ borderRadius: radii.lg }}
              >
                <View style={[styles.tile, { backgroundColor: tile.bg }]}>
                  <Icon name={tile.icon} size={28} color={tile.fg} />
                  <AppText
                    variant="caption"
                    weight="600"
                    color={colors.textPrimary}
                    style={{ textAlign: 'center' }}
                  >
                    {t(`home.tile.${tile.key}` as never)}
                  </AppText>
                </View>
              </Touchable>
            </View>
          ))}
        </View>
      </View>

      <View style={styles.dailyNeeds}>
        <Icon name="basket" size={32} color={colors.gold} />
        <View style={{ flex: 1, gap: spacing.xs }}>
          <AppText variant="heading">{t('dn.title')}</AppText>
          <AppText>{t('home.dailyNeedsCta')}</AppText>
        </View>
        <Button
          label={t('home.orderNow')}
          variant="accent"
          icon="arrow-forward"
          onPress={() => router.push('/daily-needs')}
        />
      </View>

      <TwoColumn
        main={
          <View style={{ gap: spacing.md }}>
            <SectionHeader
              title={t('home.latestAnnouncements')}
              actionLabel={t('home.seeAll')}
              onAction={() => router.push('/announcements')}
            />
            {notices.length === 0 ? (
              <EmptyState icon="megaphone-outline" message={t('home.noAnnouncements')} />
            ) : (
              notices.map((a) => <AnnouncementCard key={a.id} announcement={a} />)
            )}
          </View>
        }
        side={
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
        }
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  banner: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.lg,
    padding: spacing.xl,
    borderRadius: radii.xl,
    borderBottomRightRadius: 56,
    backgroundColor: colors.primary,
  },
  bannerArt: {
    width: 72,
    height: 72,
    borderRadius: radii.pill,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.deepGreen,
  },
  tiles: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'flex-start' },
  tile: {
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.xs,
    minHeight: 92,
    padding: spacing.sm,
    borderRadius: radii.lg,
  },
  dailyNeeds: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: spacing.md,
    padding: spacing.lg,
    borderRadius: radii.lg,
    backgroundColor: colors.goldSoft,
  },
});
