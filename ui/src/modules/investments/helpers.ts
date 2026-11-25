import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from './currency';

export const formatCurrency = (value: number | null | undefined, currencyCode = MAIN_CURRENCY_CODE): string => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '—';
  }

  const normalizedCurrencyCode = normalizeCurrencyCode(currencyCode);

  return new Intl.NumberFormat('pl-PL', {
    style: 'currency',
    currency: normalizedCurrencyCode,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(value);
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
  return new Intl.DateTimeFormat('pl-PL', {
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
