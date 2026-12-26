import { useTranslation } from 'react-i18next';
import { LANGUAGE_STORAGE_KEY, normalizeAppLanguage } from '../i18n';

export function LanguageSwitcher() {
  const { i18n } = useTranslation();

  const activeLanguage = normalizeAppLanguage(i18n.resolvedLanguage ?? i18n.language);

  const changeLanguage = (lng: string) => {
    localStorage.setItem(LANGUAGE_STORAGE_KEY, lng);
    i18n.changeLanguage(lng);
  };

  return (
    <div className="flex rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 overflow-hidden">
      <button
        onClick={() => changeLanguage('en')}
        className={`min-w-11 px-3 sm:px-5 py-2.5 text-sm font-bold transition-all duration-300 ${
          activeLanguage === 'en'
            ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/50'
            : 'text-light-700 dark:text-gray-300 hover:bg-light-200/50 dark:hover:bg-dark-700/50'
        }`}
      >
        EN
      </button>
      <button
        onClick={() => changeLanguage('pl')}
        className={`min-w-11 px-3 sm:px-5 py-2.5 text-sm font-bold transition-all duration-300 ${
          activeLanguage === 'pl'
            ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/50'
            : 'text-light-700 dark:text-gray-300 hover:bg-light-200/50 dark:hover:bg-dark-700/50'
        }`}
      >
        PL
      </button>
    </div>
  );
}
