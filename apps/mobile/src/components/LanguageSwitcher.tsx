import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { LANGUAGES } from '../i18n/languages';
import { useLang } from '../i18n/useLang';
import { useDemo } from '../state/DemoStateProvider';
import { spacing } from '../theme/tokens';
import { Chip } from './Chip';

/** Each language is named in its own script so it is recognizable whatever the current language is. */
export function LanguageSwitcher() {
  const { t } = useTranslation();
  const current = useLang();
  const { actions } = useDemo();
  return (
    <View
      accessibilityRole="radiogroup"
      accessibilityLabel={t('common.language')}
      style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }}
    >
      {LANGUAGES.map((lang) => (
        <Chip
          key={lang}
          lang={lang}
          label={t(`languages.${lang}`)}
          selected={current === lang}
          onPress={() => actions.setLanguage(lang)}
        />
      ))}
    </View>
  );
}
