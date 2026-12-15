/**
 * Reference design tokens (steering: ux-accessibility). These are configurable defaults; runtime brand
 * profiles arrive with task 1.9. Orange is an accent only: it fails contrast as text on light surfaces,
 * so text on orange uses `deepGreen`, and orange text never appears on white.
 */
export const colors = {
  primary: '#176B45',
  deepGreen: '#123A2B',
  accent: '#EB892F',
  info: '#2878AB',
  background: '#F7FBF4',
  surface: '#FFFFFF',
  border: '#D9E4DD',

  textPrimary: '#123A2B',
  textSecondary: '#3F5B4E',
  onPrimary: '#FFFFFF',
  onAccent: '#123A2B',

  primarySoft: '#E3F1E8',
  accentSoft: '#FDEBD6',
  accentText: '#7A3E00',
  infoSoft: '#E2F0F8',
  infoText: '#1D5C85',

  danger: '#B3261E',
  dangerSoft: '#FBE7E5',

  // Quick-action tile families (Home). Text and icons on these use the matching dark colour.
  purple: '#5E3591',
  purpleSoft: '#EFE7F8',
  gold: '#6B4E00',
  goldSoft: '#FFF1C2',
  focusRing: '#2878AB',
  overlay: 'rgba(18, 58, 43, 0.08)',
} as const;

export const spacing = { xs: 4, sm: 8, md: 12, lg: 16, xl: 24, xxl: 32 } as const;

export const radii = { sm: 8, md: 12, lg: 16, xl: 24, pill: 999 } as const;

/** Minimum interactive target in points (WCAG 2.2 / platform guidance). */
export const MIN_TARGET = 44;

export const fontSizes = {
  display: 30,
  title: 24,
  heading: 18,
  body: 16,
  label: 15,
  /** Metadata only. Body text stays at 16 or larger. */
  caption: 14,
} as const;

export type FontVariant = keyof typeof fontSizes;

/** Telugu glyphs have tall ascenders and stacked vowel signs, so they need more line height. */
export const lineHeightFactor = { en: 1.4, te: 1.7 } as const;

export const shadows = {
  card: {
    shadowColor: '#123A2B',
    shadowOpacity: 0.07,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 3 },
    elevation: 2,
  },
} as const;
