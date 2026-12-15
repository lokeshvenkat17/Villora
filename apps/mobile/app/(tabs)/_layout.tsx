import { Redirect, Tabs } from 'expo-router';
import type { ColorValue } from 'react-native';
import { useTranslation } from 'react-i18next';
import { StyleSheet, useWindowDimensions, View } from 'react-native';

import { Icon, type IconName } from '../../src/components/Icon';
import { TopBar } from '../../src/components/Header';
import { useDemo } from '../../src/state/DemoStateProvider';
import { useBreakpoint } from '../../src/theme/breakpoints';
import { colors, radii, spacing } from '../../src/theme/tokens';

function tabIcon(active: IconName, inactive: IconName) {
  return function TabIcon({ focused, color }: { focused: boolean; color: ColorValue }) {
    // The navigator passes the active/inactive tint; fall back to the brand color if it is not a plain string.
    return (
      <Icon
        name={focused ? active : inactive}
        size={24}
        color={typeof color === 'string' ? color : colors.primary}
      />
    );
  };
}

/** The centre action is visually distinct, as in the reference design. Orange carries dark text/icon. */
function CreateIcon() {
  return (
    <View style={styles.createIcon}>
      <Icon name="add" size={28} color={colors.onAccent} />
    </View>
  );
}

// Routes that live inside the tab navigator (so the tab bar / sidebar stays visible) but are not tabs.
const HIDDEN_ROUTES = [
  'announcements',
  'announcement/[id]',
  'events',
  'event/[id]',
  'directory',
  'profile',
  'about',
  'sign-in',
  'daily-needs',
  'shop/[sellerId]',
  'orders',
];

/**
 * Home, Community, Create, Notifications, More. Phones get bottom tabs; wide screens get a left sidebar so
 * the desktop browser uses its width. Visiting this group without a chosen village goes back to welcome.
 */
export default function TabsLayout() {
  const { t } = useTranslation();
  const { state, ready } = useDemo();
  const bp = useBreakpoint();
  const { width } = useWindowDimensions();
  const sidebar = bp === 'wide';

  // Wait for stored state before deciding; redirecting early would send a returning user to welcome.
  if (!ready) return null;
  if (!state.onboarded || !state.villageId) {
    return <Redirect href="/welcome" />;
  }

  return (
    <Tabs
      backBehavior="history"
      screenOptions={{
        header: () => <TopBar />,
        tabBarPosition: sidebar ? 'left' : 'bottom',
        tabBarVariant: sidebar ? 'material' : 'uikit',
        tabBarLabelPosition: sidebar ? 'beside-icon' : 'below-icon',
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.textSecondary,
        tabBarActiveBackgroundColor: sidebar ? colors.primarySoft : undefined,
        // Five bottom tabs on a 360-390pt phone leave about 72pt each; 11pt keeps "Notifications" from clipping.
        tabBarLabelStyle: {
          fontSize: sidebar ? 16 : width < 360 ? 10 : 11,
          fontWeight: sidebar ? '600' : '500',
        },
        tabBarStyle: sidebar ? styles.sidebar : styles.bottomBar,
        tabBarItemStyle: sidebar ? styles.sidebarItem : styles.bottomItem,
        sceneStyle: { backgroundColor: colors.background },
      }}
    >
      <Tabs.Screen
        name="home"
        options={{ title: t('nav.home'), tabBarIcon: tabIcon('home', 'home-outline') }}
      />
      <Tabs.Screen
        name="community"
        options={{ title: t('nav.community'), tabBarIcon: tabIcon('people', 'people-outline') }}
      />
      <Tabs.Screen
        name="create"
        options={{
          title: t('nav.create'),
          tabBarIcon: sidebar ? tabIcon('add-circle', 'add-circle-outline') : () => <CreateIcon />,
          // The centre action is narrower than a text tab, which leaves the others room for "Notifications".
          tabBarItemStyle: sidebar ? styles.sidebarItem : styles.createItem,
        }}
      />
      <Tabs.Screen
        name="notifications"
        options={{
          title: t('nav.notifications'),
          tabBarIcon: tabIcon('notifications', 'notifications-outline'),
        }}
      />
      <Tabs.Screen
        name="more"
        options={{
          title: t('nav.more'),
          tabBarIcon: tabIcon('ellipsis-horizontal-circle', 'ellipsis-horizontal-circle-outline'),
        }}
      />
      {HIDDEN_ROUTES.map((name) => (
        <Tabs.Screen
          key={name}
          name={name}
          options={{ tabBarButton: () => null, tabBarItemStyle: { display: 'none' } }}
        />
      ))}
    </Tabs>
  );
}

const styles = StyleSheet.create({
  bottomBar: {
    backgroundColor: colors.surface,
    borderTopColor: colors.border,
    minHeight: 64,
    paddingTop: 4,
  },
  sidebar: {
    width: 248,
    backgroundColor: colors.surface,
    borderRightColor: colors.border,
    paddingTop: spacing.lg,
    paddingHorizontal: spacing.sm,
  },
  // No horizontal padding: five tabs share about 390pt and "Notifications" needs the full width.
  bottomItem: { paddingHorizontal: 0 },
  createItem: { paddingHorizontal: 0, flex: 0.7 },
  sidebarItem: {
    justifyContent: 'flex-start',
    paddingHorizontal: spacing.md,
    minHeight: 48,
    borderRadius: radii.md,
    marginBottom: spacing.xs,
  },
  createIcon: {
    width: 48,
    height: 48,
    borderRadius: 24,
    marginTop: -12,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.accent,
  },
});
