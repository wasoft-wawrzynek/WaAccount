import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getDegiroSales } from '../../../../api';
import { LoadingCard } from '../../../../components/LoadingCard';
import type { SaleDetails } from '../../../../api';
import { getErrorMessage, groupByYear } from '../../shared/helpers';
import { YearSummary } from '../components/YearSummary';
import { historyCache } from '../historyCache';
import { SaleListItem } from '../components/SaleListItem';

export function SalesTab() {
  const { t } = useTranslation();
  const [salesLoading, setSalesLoading] = useState<boolean>(false);
  const [salesResult, setSalesResult] = useState<SaleDetails[] | null>(historyCache.sales);
  const [error, setError] = useState<string>('');
  const [expandedSaleKey, setExpandedSaleKey] = useState<string | null>(null);

  // Effect Event: runs once on mount but always sees the current translation function.
  const loadSales = useEffectEvent(async () => {
    if (historyCache.sales) {
      setSalesResult(historyCache.sales);
      return;
    }

    setSalesLoading(true);
    setError('');

    try {
      const result = await getDegiroSales();
      historyCache.sales = result;
      setSalesResult(result);
    } catch (err) {
      setError(getErrorMessage(err, t));
    } finally {
      setSalesLoading(false);
    }
  });

  useEffect(() => {
    void loadSales();
  }, []);

  const sortedSales = useMemo(
    () =>
      salesResult
        ? [...salesResult].sort(
            (left, right) =>
              new Date(right.transactionDate).getTime() - new Date(left.transactionDate).getTime()
          )
        : [],
    [salesResult]
  );

  const yearlySales = useMemo(() => groupByYear(sortedSales), [sortedSales]);

  return (
    <div className="space-y-4">
      {salesLoading && (
        <LoadingCard message={t('degiro.sales.loading')} />
      )}

      {!salesLoading && sortedSales.length === 0 && (
        <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300">
          {t('degiro.sales.empty')}
        </div>
      )}

      {yearlySales.map(([year, sales]) => (
        <div key={`year-${year}`} className="space-y-4">
          <div className="flex items-center gap-4 py-4">
            <h2 className="text-3xl font-black text-dark-900 dark:text-primary-300">{year}</h2>
            <div className="h-1 flex-1 bg-gradient-to-r from-primary-500/50 to-transparent rounded-full"></div>
          </div>

          <YearSummary
            itemsCount={sales.length}
            totalPln={sales.reduce((sum, sale) => sum + (sale.totalResultPln ?? 0), 0)}
            totalLabel={t('degiro.summary.totalResultPln')}
          />

          {sales.map((sale, saleIndex) => {
            const saleKey = `${year}-${saleIndex}`;
            const isExpanded = expandedSaleKey === saleKey;

            return (
              <SaleListItem
                key={`${sale.productIsin ?? sale.productName ?? 'sale'}-${sale.transactionDate}-${saleIndex}`}
                sale={sale}
                saleIndex={saleIndex}
                isExpanded={isExpanded}
                onToggle={() => setExpandedSaleKey(isExpanded ? null : saleKey)}
              />
            );
          })}
        </div>
      ))}

      {error && (
        <div className="p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 backdrop-blur-sm rounded-2xl animate-in fade-in slide-in-from-top-4 duration-500">
          <div className="flex items-start gap-4">
            <svg className="w-6 h-6 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
          </div>
        </div>
      )}
    </div>
  );
}
