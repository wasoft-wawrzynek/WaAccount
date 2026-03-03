import type { TFunction } from 'i18next';
import type { ApiError, ExchangeRateDetails } from '../../../api';

export const getErrorMessage = (err: unknown, t: TFunction): string => {
  if (err instanceof Error && err.message) {
    return err.message;
  }

  const apiError = err as ApiError;
  return apiError.message || t('common.error');
};

export const formatDate = (value?: string | null): string => {
  if (!value) {
    return '—';
  }

  const parsedDate = new Date(value);
  if (Number.isNaN(parsedDate.getTime())) {
    return value;
  }

  return parsedDate.toLocaleDateString();
};

export const formatDateTime = (value?: string | null): string => {
  if (!value) {
    return '—';
  }

  const parsedDate = new Date(value);
  if (Number.isNaN(parsedDate.getTime())) {
    return value;
  }

  const formattedDate = parsedDate.toLocaleDateString();
  const formattedTime = parsedDate.toLocaleTimeString(undefined, {
    hour: '2-digit',
    minute: '2-digit',
  });

  return `${formattedDate} ${formattedTime}`;
};

export const formatCurrency = (value: number | null | undefined, currencyCode: string): string => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '—';
  }

  const forcedSymbols: Record<string, string> = {
    EUR: '€',
    USD: '$',
    GBP: '£',
    PLN: 'zł',
  };

  const formatter = new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency: currencyCode,
    currencyDisplay: 'narrowSymbol',
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  if (!forcedSymbols[currencyCode]) {
    return formatter.format(value);
  }

  const parts = formatter.formatToParts(value);
  return parts
    .map((part) => (part.type === 'currency' ? forcedSymbols[currencyCode] : part.value))
    .join('');
};

export const toPln = (
  value: number | null | undefined,
  currencyCode: string,
  exchangeRate?: ExchangeRateDetails | null
): number | null => {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return null;
  }

  if (currencyCode.trim().toUpperCase() === 'PLN') {
    return value;
  }

  if (!exchangeRate?.rate || Number.isNaN(exchangeRate.rate)) {
    return null;
  }

  return value * exchangeRate.rate;
};

export const groupByYear = <T extends { transactionDate: string }>(items: T[]): [number, T[]][] => {
  const grouped = new Map<number, T[]>();

  items.forEach((item) => {
    const year = new Date(item.transactionDate).getFullYear();
    if (!grouped.has(year)) {
      grouped.set(year, []);
    }
    grouped.get(year)!.push(item);
  });

  return Array.from(grouped.entries()).sort(([yearA], [yearB]) => yearB - yearA);
};
