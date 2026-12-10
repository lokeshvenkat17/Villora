import { useTranslation } from 'react-i18next';
import { Text, type TextProps } from 'react-native';

import type { Lang } from '../i18n/languages';
import { colors, fontSizes, lineHeightFactor, type FontVariant } from '../theme/tokens';

type Props = TextProps & {
  variant?: FontVariant;
  color?: string;
  weight?: '400' | '500' | '600' | '700';
  /** Language the text is written in, when it differs from the interface language (user content). */
  lang?: Lang;
};

const HEADING_VARIANTS: readonly FontVariant[] = ['display', 'title', 'heading'];

/**
 * The single text primitive. It sets size, a language-aware line height (Telugu needs more), and marks
 * the content language for screen readers (`lang` on web, `accessibilityLanguage` on iOS).
 */
export function AppText({
  variant = 'body',
  color = colors.textPrimary,
  weight,
  lang,
  style,
  ...rest
}: Props) {
  const { i18n } = useTranslation();
  const effective: Lang = lang ?? (i18n.language === 'te' ? 'te' : 'en');
  const size = fontSizes[variant];
  const languageProps = lang ? ({ lang } as Record<string, string>) : undefined;

  return (
    <Text
      {...languageProps}
      accessibilityLanguage={lang}
      {...rest}
      style={[
        {
          fontSize: size,
          lineHeight: Math.round(size * lineHeightFactor[effective]),
          color,
          fontWeight: weight ?? (HEADING_VARIANTS.includes(variant) ? '700' : '400'),
        },
        style,
      ]}
    />
  );
}
