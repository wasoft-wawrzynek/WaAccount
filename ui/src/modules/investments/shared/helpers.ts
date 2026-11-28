import i18n, { normalizeAppLanguage } from '../../../i18n';
import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from './currency';

/**
 * Locale for numbers, amounts and dates: follows the UI language. Components re-render on language
 * change through `useTranslation`, so formatting picks up the new locale.
 */
export const getFormatLocale = (language: string = i18n.language): string =>
  normalizeAppLanguage(language) === 'en' ? 'en-US' : 'pl-PL';

const currencyFormatters = new Map<string, Intl.NumberFormat>();

export const formatCurrency = (value: number | null | undefined, currencyCode = MAIN_CURRENCY_CODE): string => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '—';
  }

  const locale = getFormatLocale();
  const normalizedCurrencyCode = normalizeCurrencyCode(currencyCode);
  const cacheKey = `${locale}|${normalizedCurrencyCode}`;
  let formatter = currencyFormatters.get(cacheKey);
  if (!formatter) {
    formatter = new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: normalizedCurrencyCode,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
    currencyFormatters.set(cacheKey, formatter);
  }

  return formatter.format(value);
};

export const formatSignedCurrency = (value: number | null | undefined, currencyCode = MAIN_CURRENCY_CODE): string => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '—';
  }

  const absFormatted = formatCurrency(Math.abs(value), currencyCode);
  if (value > 0) {
    return `+${absFormatted}`;
  }

  if (value < 0) {
    return `-${absFormatted}`;
  }

  return absFormatted;
};

export const getSignedAmountClass = (value: number | null | undefined): string => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return 'text-dark-800 dark:text-gray-200';
  }

  if (value > 0) {
    return 'text-emerald-600 dark:text-emerald-400';
  }

  if (value < 0) {
    return 'text-red-600 dark:text-red-400';
  }

  return 'text-dark-700 dark:text-gray-300';
};

export const formatApproximatePln = (value: number | null | undefined): string | null => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return null;
  }

  return `~ ${formatCurrency(value, MAIN_CURRENCY_CODE)}`;
};

export const formatDate = (value: string): string => {
  return new Intl.DateTimeFormat(getFormatLocale(), {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date(value));
};

export const toUtcIsoDate = (dateValue: string): string => {
  return new Date(`${dateValue}T00:00:00Z`).toISOString();
};

/** YYYY-MM-DD of the user's local calendar day (toISOString() would give the UTC day). */
export const getLocalDateInputValue = (date: Date = new Date()): string => {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
};
