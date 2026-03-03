import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getDegiroDividends } from '../../../../api';
import { LoadingCard } from '../../../../components/LoadingCard';
import type { Dividend } from '../../../../api';
import { formatCurrency, formatDate, formatDateTime, getErrorMessage, groupByYear, toPln } from '../../shared/helpers';
import { YearSummary } from '../components/YearSummary';
import { historyCache } from '../historyCache';

export function DividendsTab() {
  const { t } = useTranslation();
  const [dividendsLoading, setDividendsLoading] = useState<boolean>(false);
  const [dividendsResult, setDividendsResult] = useState<Dividend[] | null>(historyCache.dividends);
  const [error, setError] = useState<string>('');
  const [expandedDividendKey, setExpandedDividendKey] = useState<string | null>(null);

  const loadDividends = async () => {
    if (historyCache.dividends) {
      setDividendsResult(historyCache.dividends);
      return;
    }

    setDividendsLoading(true);
    setError('');

    try {
      const result = await getDegiroDividends();
      historyCache.dividends = result;
      setDividendsResult(result);
    } catch (err) {
      setError(getErrorMessage(err, t));
    } finally {
      setDividendsLoading(false);
    }
  };

  useEffect(() => {
    void loadDividends();
  }, []);

  const sortedDividends = useMemo(
    () =>
      dividendsResult
        ? [...dividendsResult].sort(
            (left, right) =>
              new Date(right.transactionDate).getTime() - new Date(left.transactionDate).getTime()
          )
        : [],
    [dividendsResult]
  );

  const yearlyDividends = useMemo(() => groupByYear(sortedDividends), [sortedDividends]);

  return (
    <div className="space-y-4">
      {dividendsLoading && (
        <LoadingCard message={t('degiro.dividends.loading')} />
      )}

      {!dividendsLoading && sortedDividends.length === 0 && (
        <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300">
          {t('degiro.dividends.empty')}
        </div>
      )}

      {yearlyDividends.map(([year, dividends]) => (
        <div key={`year-${year}`} className="space-y-4">
          <div className="flex items-center gap-4 py-4">
            <h2 className="text-3xl font-black text-dark-900 dark:text-primary-300">{year}</h2>
            <div className="h-1 flex-1 bg-gradient-to-r from-primary-500/50 to-transparent rounded-full"></div>
          </div>

          <YearSummary
            itemsCount={dividends.length}
            totalPln={dividends.reduce(
              (sum, dividend) => sum + (toPln(dividend.amount, dividend.currencyCode, dividend.exchangeRate) ?? 0),
              0
            )}
            totalLabel={t('degiro.summary.totalPln')}
          />

          {dividends.map((dividend, index) => {
            const dividendKey = `${year}-${index}`;
            const isExpanded = expandedDividendKey === dividendKey;
            const originalAmount = formatCurrency(dividend.amount, dividend.currencyCode);
            const plnAmount = formatCurrency(
              toPln(dividend.amount, dividend.currencyCode, dividend.exchangeRate),
              'PLN'
            );

            return (
              <div
                key={`${dividend.productIsin ?? dividend.productName ?? 'dividend'}-${dividend.transactionDate}-${index}`}
                className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/20 dark:border-primary-500/20 backdrop-blur-sm rounded-2xl overflow-hidden"
              >
                <button
                  type="button"
                  onClick={() => setExpandedDividendKey(isExpanded ? null : dividendKey)}
                  className="w-full text-left p-6 hover:bg-light-100/70 dark:hover:bg-black/70 transition-colors flex items-center justify-between gap-4"
                >
                  <div className="flex-1">
                    <h3 className="text-xl font-black text-dark-900 dark:text-primary-300">
                      {dividend.productName || t('degiro.common.unknownProduct')}
                    </h3>
                    <p className="text-sm text-light-700 dark:text-gray-400">{dividend.productIsin || '—'}</p>
                  </div>
                  <div className="text-right w-fit flex flex-col items-end gap-1">
                    <p className="text-sm font-semibold text-light-700 dark:text-gray-400">{t('degiro.dividends.paidOn')}</p>
                    <p className="text-base font-bold text-dark-900 dark:text-white">{formatDateTime(dividend.transactionDate)}</p>
                  </div>
                  <div className="text-right w-fit flex flex-col items-end gap-1">
                    <div className="px-2.5 py-1 rounded-lg border border-primary-600/30 dark:border-primary-500/30 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-sm font-bold text-dark-900 dark:text-white leading-tight">{originalAmount}</p>
                      <p className="text-xs font-semibold text-light-700 dark:text-gray-400 leading-tight mt-0.5">{plnAmount}</p>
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
                  <div className="px-6 pb-6 space-y-4 border-t border-primary-600/20 dark:border-primary-500/20 pt-5">
                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.description')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white">{dividend.description || t('degiro.common.noDescription')}</p>
                    </div>

                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.exchangeRate')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white">
                        {dividend.exchangeRate && dividend.exchangeRate.rate
                          ? `${dividend.exchangeRate.currencyCode}/PLN: ${dividend.exchangeRate.rate}`
                          : '—'}
                      </p>
                      <p className="text-xs text-light-700 dark:text-gray-400 mt-1">
                        {t('degiro.common.rateDate')}: {formatDate(dividend.exchangeRate?.publishDate ?? null)}
                      </p>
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
