import '../src/i18n';

import { Ionicons } from '@expo/vector-icons';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { StyleSheet, View } from 'react-native';

import { BrandMark } from '../src/components/Header';
import { ContentProvider } from '../src/data/ContentProvider';
import { DemoStateProvider, useDemo } from '../src/state/DemoStateProvider';
import { colors } from '../src/theme/tokens';

const queryClient = new QueryClient();

/**
 * The navigator is always mounted so Expo Router keeps the incoming URL (a deep link or reload on
 * /events must land on /events). While stored state and the icon font load, a loading view covers it.
 */
function Shell() {
  const { ready } = useDemo();
  const [fontsLoaded, fontError] = useFonts(Ionicons.font);
  const loaded = ready && (fontsLoaded || fontError);
  return (
    <>
      <StatusBar style="dark" />
      <Stack
        screenOptions={{ headerShown: false, contentStyle: { backgroundColor: colors.background } }}
      />
      {loaded ? null : (
        <View style={[StyleSheet.absoluteFill, styles.loading]}>
          <BrandMark size={72} />
        </View>
      )}
    </>
  );
}

export default function RootLayout() {
  return (
    <QueryClientProvider client={queryClient}>
      <ContentProvider>
        <DemoStateProvider>
          <Shell />
        </DemoStateProvider>
      </ContentProvider>
    </QueryClientProvider>
  );
}

const styles = StyleSheet.create({
  loading: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.background,
  },
});
