import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getDegiroSales } from '../../../api';
import { LoadingCard } from '../../LoadingCard';
import type { SaleDetails } from '../../../api';
import { formatCurrency, formatDate, getErrorMessage, groupByYear, toPln } from './helpers';
import { YearSummary } from './YearSummary';
import { historyCache } from './historyCache';

export function SalesTab() {
  const { t } = useTranslation();
  const [salesLoading, setSalesLoading] = useState<boolean>(false);
  const [salesResult, setSalesResult] = useState<SaleDetails[] | null>(historyCache.sales);
  const [error, setError] = useState<string>('');
  const [expandedSaleKey, setExpandedSaleKey] = useState<string | null>(null);

  const loadSales = async () => {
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
  };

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
            const originalAmount = formatCurrency(sale.amount, sale.currencyCode);
            const plnAmount = formatCurrency(toPln(sale.amount, sale.currencyCode, sale.exchangeRate), 'PLN');
            const originalPrice = formatCurrency(sale.price ?? null, sale.currencyCode);
            const plnPrice = formatCurrency(toPln(sale.price ?? null, sale.currencyCode, sale.exchangeRate), 'PLN');
            const originalGainLoss = formatCurrency(sale.totalResult, sale.currencyCode);
            const plnGainLoss = formatCurrency(sale.totalResultPln, 'PLN');
            const isNegativeGainLoss = (sale.totalResult ?? 0) < 0;
            const gainLossIndicatorClass = isNegativeGainLoss
              ? 'text-red-700 dark:text-red-300 bg-red-100/70 dark:bg-red-500/15 border-red-400/50 dark:border-red-500/40'
              : 'text-green-700 dark:text-green-300 bg-green-100/70 dark:bg-green-500/15 border-green-400/50 dark:border-green-500/40';
            const isExpanded = expandedSaleKey === saleKey;

            return (
              <div
                key={`${sale.productIsin ?? sale.productName ?? 'sale'}-${sale.transactionDate}-${saleIndex}`}
                className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/20 dark:border-primary-500/20 backdrop-blur-sm rounded-2xl overflow-hidden"
              >
                <button
                  type="button"
                  onClick={() => setExpandedSaleKey(isExpanded ? null : saleKey)}
                  className="w-full text-left p-6 hover:bg-light-100/70 dark:hover:bg-black/70 transition-colors flex items-center justify-between gap-4"
                >
                  <div className="flex-1">
                    <h3 className="text-xl font-black text-dark-900 dark:text-primary-300">
                      {sale.productName || t('degiro.common.unknownProduct')}
                    </h3>
                    <p className="text-sm text-light-700 dark:text-gray-400">{sale.productIsin || '—'}</p>
                  </div>
                  <div className="text-right w-fit flex flex-col items-end gap-1">
                    <p className="text-sm font-semibold text-light-700 dark:text-gray-400">{t('degiro.sales.soldOn')}</p>
                    <p className="text-base font-bold text-dark-900 dark:text-white">{formatDate(sale.transactionDate)}</p>
                  </div>
                  <div className="text-right w-fit flex flex-col items-end gap-1">
                    <div className={`px-2.5 py-1 rounded-lg border ${gainLossIndicatorClass}`}>
                      <p className="text-sm font-bold leading-tight">{originalGainLoss}</p>
                      <p className="text-xs font-semibold leading-tight mt-0.5">{plnGainLoss}</p>
                    </div>
                  </div>
                  <div className="flex items-center self-center">
                    <svg
                      className={`w-7 h-7 text-primary-500 transition-transform ${isExpanded ? 'rotate-180' : ''}`}
                      fill="none"
                      viewBox="0 0 24 24"
                      stroke="currentColor"
                    >
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 14l-7 7m0 0l-7-7m7 7V3" />
                    </svg>
                  </div>
                </button>

                {isExpanded && (
                  <div className="px-6 pb-6 space-y-5 border-t border-primary-600/20 dark:border-primary-500/20 pt-5">
                    <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-4">
                      <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.soldQuantity')}</p>
                        <p className="text-lg font-bold text-dark-900 dark:text-white">{sale.quantity ?? '—'}</p>
                      </div>
                      <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.sellPricePerUnit')}</p>
                        <p className="text-sm font-bold text-dark-900 dark:text-white">{originalPrice}</p>
                        <p className="text-xs text-light-700 dark:text-gray-400">{plnPrice}</p>
                      </div>
                      <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.saleTotalAmount')}</p>
                        <p className="text-sm font-bold text-dark-900 dark:text-white">{originalAmount}</p>
                        <p className="text-xs text-light-700 dark:text-gray-400">{plnAmount}</p>
                      </div>
                      <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.totalGainLoss')}</p>
                        <p className="text-sm font-bold text-dark-900 dark:text-white">{originalGainLoss}</p>
                        <p className="text-xs text-light-700 dark:text-gray-400">{plnGainLoss}</p>
                      </div>
                    </div>

                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.exchangeRate')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white">
                        {sale.exchangeRate && sale.exchangeRate.rate
                          ? `${sale.exchangeRate.currencyCode}/PLN: ${sale.exchangeRate.rate}`
                          : '—'}
                      </p>
                      <p className="text-xs text-light-700 dark:text-gray-400 mt-1">
                        {t('degiro.common.rateDate')}: {formatDate(sale.exchangeRate?.publishDate ?? null)}
                      </p>
                    </div>

                    <div className="space-y-3">
                      <h4 className="text-lg font-black text-dark-900 dark:text-primary-300">{t('degiro.sales.purchaseLots.title')}</h4>
                      {sale.allocations.length === 0 && (
                        <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40 text-sm text-light-700 dark:text-gray-300">
                          {t('degiro.sales.purchaseLots.empty')}
                        </div>
                      )}
                      {sale.allocations.map((allocation, allocationIndex) => {
                        const originalPurchasePrice = formatCurrency(allocation.purchasePricePerUnit, sale.currencyCode);
                        const plnPurchasePrice = formatCurrency(
                          toPln(
                            allocation.purchasePricePerUnit,
                            sale.currencyCode,
                            allocation.purchaseExchangeRate
                          ),
                          'PLN'
                        );
                        const originalLotGainLoss = formatCurrency(allocation.totalResult, sale.currencyCode);
                        const plnLotGainLoss = formatCurrency(allocation.totalResultPln, 'PLN');
                        const purchaseExchangeRate = allocation.purchaseExchangeRate;
                        const purchaseExchangeRateValue =
                          purchaseExchangeRate && purchaseExchangeRate.rate
                            ? `${purchaseExchangeRate.currencyCode ?? sale.currencyCode}/PLN: ${purchaseExchangeRate.rate}`
                            : '—';
                        const purchaseExchangeRateDate = formatDate(purchaseExchangeRate?.publishDate ?? null);

                        return (
                          <div
                            key={`${sale.transactionDate}-${allocation.purchaseDate}-${allocationIndex}`}
                            className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40"
                          >
                            <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-5 gap-4">
                              <div>
                                <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.purchasedOn')}</p>
                                <p className="text-sm font-semibold text-dark-900 dark:text-white">{formatDate(allocation.purchaseDate)}</p>
                              </div>
                              <div>
                                <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.allocatedQuantity')}</p>
                                <p className="text-sm font-semibold text-dark-900 dark:text-white">{allocation.quantitySold}</p>
                              </div>
                              <div>
                                <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.purchasePricePerUnit')}</p>
                                <p className="text-sm font-semibold text-dark-900 dark:text-white">{originalPurchasePrice}</p>
                                <p className="text-xs text-light-700 dark:text-gray-400">{plnPurchasePrice}</p>
                              </div>
                              <div>
                                <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.exchangeRate')}</p>
                                <p className="text-sm font-semibold text-dark-900 dark:text-white">{purchaseExchangeRateValue}</p>
                                <p className="text-xs text-light-700 dark:text-gray-400">{t('degiro.common.rateDate')}: {purchaseExchangeRateDate}</p>
                              </div>
                              <div>
                                <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.lotGainLoss')}</p>
                                <p className="text-sm font-semibold text-dark-900 dark:text-white">{originalLotGainLoss}</p>
                                <p className="text-xs text-light-700 dark:text-gray-400">{plnLotGainLoss}</p>
                              </div>
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </div>
                )}
              </div>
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
