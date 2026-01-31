import i18n from 'i18next';
import { initReactI18next } from '../node_modules/react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector/cjs';

const resources = {
  en: {
    translation: {
      title: "Invoice Processor",
      monthLabel: "Month",
      yearLabel: "Year",
      processButton: "Process Invoice",
      resultTitle: "Result",
      error: "Error occurred",
      processing: "Processing...",
      monthPlaceholder: "1-12",
      yearPlaceholder: "e.g., 2025"
    }
  },
  pl: {
    translation: {
      title: "Procesor Faktur",
      monthLabel: "Miesiąc",
      yearLabel: "Rok",
      processButton: "Przetwórz Fakturę",
      resultTitle: "Wynik",
      error: "Wystąpił błąd",
      processing: "Przetwarzanie...",
      monthPlaceholder: "1-12",
      yearPlaceholder: "np. 2025"
    }
  }
};

i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'en',
    interpolation: {
      escapeValue: false
    }
  });

export default i18n;
