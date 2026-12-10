import { Children, type ReactNode } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';

import { contentMaxWidth, useBreakpoint } from '../theme/breakpoints';
import { colors, spacing } from '../theme/tokens';

/** Scrollable page with a centered, width-limited column. Content width adapts to the screen. */
export function Screen({ children }: { children: ReactNode }) {
  const bp = useBreakpoint();
  return (
    <ScrollView
      style={styles.scroll}
      contentContainerStyle={styles.scrollContent}
      keyboardShouldPersistTaps="handled"
    >
      <View
        style={{
          width: '100%',
          maxWidth: contentMaxWidth(bp),
          alignSelf: 'center',
          padding: bp === 'compact' ? spacing.lg : spacing.xl,
          gap: spacing.xl,
        }}
      >
        {children}
      </View>
    </ScrollView>
  );
}

/** Main column plus a side column on wide screens; a single stacked column otherwise. */
export function TwoColumn({ main, side }: { main: ReactNode; side: ReactNode }) {
  const bp = useBreakpoint();
  if (bp !== 'wide') {
    return (
      <View style={{ gap: spacing.xl }}>
        {main}
        {side}
      </View>
    );
  }
  return (
    <View style={{ flexDirection: 'row', gap: spacing.xl, alignItems: 'flex-start' }}>
      <View style={{ flex: 3, gap: spacing.xl }}>{main}</View>
      <View style={{ flex: 2, gap: spacing.xl }}>{side}</View>
    </View>
  );
}

/** Cards in one column on narrow screens and two columns on wide screens. */
export function CardGrid({ children }: { children: ReactNode }) {
  const bp = useBreakpoint();
  const twoColumns = bp === 'wide';
  return (
    <View
      style={{
        flexDirection: 'row',
        flexWrap: 'wrap',
        justifyContent: 'space-between',
        rowGap: spacing.md,
      }}
    >
      {Children.toArray(children).map((child, index) => (
        <View key={index} style={{ width: twoColumns ? '49%' : '100%' }}>
          {child}
        </View>
      ))}
    </View>
  );
}

/** Horizontally wrapping row, for chips. */
export function Row({ children }: { children: ReactNode }) {
  return <View style={styles.row}>{children}</View>;
}

const styles = StyleSheet.create({
  scroll: { flex: 1, backgroundColor: colors.background },
  scrollContent: { flexGrow: 1 },
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
