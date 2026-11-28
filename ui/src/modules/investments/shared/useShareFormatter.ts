import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';

/** Formats a 0–1 share as a percentage with one decimal, in the current language. */
export function useShareFormatter(): (share: number) => string {
  const { i18n } = useTranslation();

  return useMemo(() => {
    const formatter = new Intl.NumberFormat(i18n.language || undefined, {
      style: 'percent',
      minimumFractionDigits: 1,
      maximumFractionDigits: 1,
    });
    return (share: number) => formatter.format(share);
  }, [i18n.language]);
}
