import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import enTranslations from './locales/en.json';
import plTranslations from './locales/pl.json';

export const LANGUAGE_STORAGE_KEY = 'waaccount_language';

export type AppLanguage = 'en' | 'pl';

export const normalizeAppLanguage = (value?: string | null): AppLanguage => {
  const rawLanguage = value?.toLowerCase().replace('_', '-');

  if (!rawLanguage) {
    return 'pl';
  }

  if (rawLanguage.startsWith('en')) {
    return 'en';
  }

  /* TODO: Add silesian language support here */

  return 'pl';
};

const resources = {
  en: {
    translation: enTranslations
  },
  pl: {
    translation: plTranslations
  }
};

i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    supportedLngs: ['en', 'pl'],
    fallbackLng: 'pl',
    nonExplicitSupportedLngs: true,
    detection: {
      order: ['localStorage', 'navigator'],
      lookupLocalStorage: LANGUAGE_STORAGE_KEY,
      caches: ['localStorage'],
      convertDetectedLanguage: (language) => normalizeAppLanguage(language)
    },
    interpolation: {
      escapeValue: false
    }
  });

export default i18n;
