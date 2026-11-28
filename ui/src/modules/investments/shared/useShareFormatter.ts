import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { getFormatLocale } from './helpers';

/** Formats a 0–1 share as a percentage with one decimal, in the current language. */
export function useShareFormatter(): (share: number) => string {
  const { i18n } = useTranslation();

  return useMemo(() => {
    const formatter = new Intl.NumberFormat(getFormatLocale(i18n.language), {
      style: 'percent',
      minimumFractionDigits: 1,
      maximumFractionDigits: 1,
    });
    return (share: number) => formatter.format(share);
  }, [i18n.language]);
}
