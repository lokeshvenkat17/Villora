import { resolveApiBaseUrl } from '../src/api/config';
import { BREAKPOINTS, breakpointFor } from '../src/theme/breakpoints';
import { colors, MIN_TARGET } from '../src/theme/tokens';

function luminance(hex: string): number {
  const channel = (offset: number) => {
    const c = parseInt(hex.slice(offset, offset + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(1) + 0.7152 * channel(3) + 0.0722 * channel(5);
}

function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number];
  return (hi + 0.05) / (lo + 0.05);
}

describe('colour contrast (WCAG 2.2 AA: 4.5:1 for text, 3:1 for non-text)', () => {
  const textPairs: [string, string, string][] = [
    ['body text on background', colors.textPrimary, colors.background],
    ['body text on surface', colors.textPrimary, colors.surface],
    ['secondary text on background', colors.textSecondary, colors.background],
    ['secondary text on surface', colors.textSecondary, colors.surface],
    ['white on primary buttons', colors.onPrimary, colors.primary],
    ['primary text on soft green', colors.primary, colors.primarySoft],
    ['primary text on surface', colors.primary, colors.surface],
    ['primary text on background', colors.primary, colors.background],
    ['dark text on accent (orange) buttons', colors.onAccent, colors.accent],
    ['important badge text', colors.accentText, colors.accentSoft],
    ['accent text on page', colors.accentText, colors.background],
    ['info badge text', colors.infoText, colors.infoSoft],
    ['white on deep green (welcome hero)', colors.onPrimary, colors.deepGreen],
    ['danger text on surface', colors.danger, colors.surface],
    ['info icon/text on soft blue tile', colors.infoText, colors.infoSoft],
    ['purple icon/text on soft purple tile', colors.purple, colors.purpleSoft],
    ['gold icon/text on soft gold tile', colors.gold, colors.goldSoft],
    ['tile label on soft gold tile', colors.textPrimary, colors.goldSoft],
    ['tile label on soft purple tile', colors.textPrimary, colors.purpleSoft],
    ['white on primary banner', colors.onPrimary, colors.primary],
  ];

  it.each(textPairs)('%s', (_name, fg, bg) => {
    expect(contrast(fg, bg)).toBeGreaterThanOrEqual(4.5);
  });

  it('focus ring is visible against both page and surface', () => {
    expect(contrast(colors.focusRing, colors.background)).toBeGreaterThanOrEqual(3);
    expect(contrast(colors.focusRing, colors.surface)).toBeGreaterThanOrEqual(3);
  });

  it('documents why orange is never used as text: it fails on light surfaces', () => {
    expect(contrast(colors.accent, colors.surface)).toBeLessThan(4.5);
  });
});

describe('layout', () => {
  it('uses a 44 point minimum target', () => {
    expect(MIN_TARGET).toBe(44);
  });

  it.each([
    [320, 'compact'],
    [390, 'compact'],
    [BREAKPOINTS.medium - 1, 'compact'],
    [BREAKPOINTS.medium, 'medium'],
    [900, 'medium'],
    [BREAKPOINTS.wide - 1, 'medium'],
    [BREAKPOINTS.wide, 'wide'],
    [1920, 'wide'],
  ])('width %i is %s', (width, expected) => {
    expect(breakpointFor(width)).toBe(expected);
  });
});

describe('resolveApiBaseUrl', () => {
  it('has no server by default in a built app', () => {
    expect(resolveApiBaseUrl({ envBaseUrl: undefined, isWeb: true, isDev: false })).toBeUndefined();
    expect(resolveApiBaseUrl({ envBaseUrl: undefined, isWeb: false, isDev: true })).toBeUndefined();
  });

  it('defaults to the local API only for a web development session', () => {
    expect(resolveApiBaseUrl({ envBaseUrl: undefined, isWeb: true, isDev: true })).toBe(
      'http://localhost:5080',
    );
  });

  it('prefers an explicit address and trims it', () => {
    expect(
      resolveApiBaseUrl({
        envBaseUrl: ' https://api.example.invalid/// ',
        isWeb: false,
        isDev: false,
      }),
    ).toBe('https://api.example.invalid');
  });

  it('treats a blank address as unset', () => {
    expect(resolveApiBaseUrl({ envBaseUrl: '   ', isWeb: false, isDev: false })).toBeUndefined();
  });
});
