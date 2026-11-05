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
