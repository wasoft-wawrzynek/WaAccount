import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { importDegiroCsv, getDegiroSales } from '../../api/index';
import type { SaleDetailsResponse, ApiError } from '../../api/index';

export function DegiroModule() {
  const { t } = useTranslation();
  const [file, setFile] = useState<File | null>(null);
  const [importLoading, setImportLoading] = useState<boolean>(false);
  const [salesLoading, setSalesLoading] = useState<boolean>(false);
  const [importResult, setImportResult] = useState<string>('');
  const [salesResult, setSalesResult] = useState<SaleDetailsResponse[] | null>(null);
  const [error, setError] = useState<string>('');
  const [isImportModalOpen, setIsImportModalOpen] = useState<boolean>(false);
  const [expandedSaleKey, setExpandedSaleKey] = useState<string | null>(null);

  const getErrorMessage = (err: unknown): string => {
    if (err instanceof Error && err.message) {
      return err.message;
    }

    const apiError = err as ApiError;
    return apiError.message || t('error');
  };

  const formatDate = (value?: string | null): string => {
    if (!value) {
      return '—';
    }

    const parsedDate = new Date(value);
    if (Number.isNaN(parsedDate.getTime())) {
      return value;
    }

    return parsedDate.toLocaleDateString();
  };

  const formatCurrency = (value: number | null | undefined, currencyCode: string): string => {
    if (value === null || value === undefined || Number.isNaN(value)) {
      return '—';
    }

    return new Intl.NumberFormat(undefined, {
      style: 'currency',
      currency: currencyCode,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(value);
  };

  const toPln = (
    value: number | null | undefined,
    currencyCode: string,
    exchangeRate?: { rate: number } | null
  ): number | null => {
    if (value === null || value === undefined || Number.isNaN(value)) {
      return null;
    }

    if (currencyCode === 'PLN') {
      return value;
    }

    if (!exchangeRate?.rate || Number.isNaN(exchangeRate.rate)) {
      return null;
    }

    return value * exchangeRate.rate;
  };

  const getSalesGroupedByYear = () => {
    const grouped = new Map<number, SaleDetailsResponse[]>();
    sortedSales.forEach((sale) => {
      const year = new Date(sale.transactionDate).getFullYear();
      if (!grouped.has(year)) {
        grouped.set(year, []);
      }
      grouped.get(year)!.push(sale);
    });
    return Array.from(grouped.entries())
      .sort(([yearA], [yearB]) => yearB - yearA);
  };

  const handleImport = async () => {
    if (!file) {
      setError(t('degiroFileRequired'));
      return;
    }

    setImportLoading(true);
    setError('');
    setImportResult('');

    try {
      const result = await importDegiroCsv({ file });
      setImportResult(
        t('degiroImportSummary', {
          transactionsImported: result.transactionsImported,
          purchaseLotsCreated: result.purchaseLotsCreated,
          lotAllocationsCreated: result.lotAllocationsCreated,
        })
      );
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setImportLoading(false);
    }
  };

  const loadSales = async () => {
    setSalesLoading(true);
    setError('');
    setSalesResult(null);

    try {
      const result = await getDegiroSales();
      setSalesResult(result);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSalesLoading(false);
    }
  };

  useEffect(() => {
    void loadSales();
  }, []);

  const sortedSales = salesResult
    ? [...salesResult].sort(
        (left, right) =>
          new Date(right.transactionDate).getTime() - new Date(left.transactionDate).getTime()
      )
    : [];

  return (
    <div className="p-8 sm:p-12 space-y-8">
      <div className="space-y-4">
        <div className="flex items-center justify-between gap-4 flex-wrap">
          <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{t('degiroSalesTitle')}</h2>
          <button
            type="button"
            onClick={() => setIsImportModalOpen(true)}
            className="px-6 py-3 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
          >
            {t('degiroOpenImportModal')}
          </button>
        </div>

        <p className="text-sm text-light-700 dark:text-gray-400">
          {t('degiroSalesHint')}
        </p>

        {salesLoading && (
          <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300">
            {t('degiroSalesLoading')}
          </div>
        )}

        {sortedSales.length === 0 && !salesLoading && (
          <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300">
            {t('degiroSalesEmpty')}
          </div>
        )}

        {getSalesGroupedByYear().map(([year, yearlySales]) => (
          <div key={`year-${year}`} className="space-y-4">
            <div className="flex items-center gap-4 py-4">
              <h2 className="text-3xl font-black text-dark-900 dark:text-primary-300">{year}</h2>
              <div className="h-1 flex-1 bg-gradient-to-r from-primary-500/50 to-transparent rounded-full"></div>
            </div>
            {yearlySales.map((sale, saleIndex) => {
          const saleKey = `${year}-${saleIndex}`;
          const originalAmount = formatCurrency(sale.amount, sale.currencyCode);
          const plnAmount = formatCurrency(toPln(sale.amount, sale.currencyCode, sale.exchangeRate), 'PLN');
          const originalPrice = formatCurrency(sale.price ?? null, sale.currencyCode);
          const plnPrice = formatCurrency(toPln(sale.price ?? null, sale.currencyCode, sale.exchangeRate), 'PLN');
          const originalGainLoss = formatCurrency(sale.totalGainLoss, sale.currencyCode);
          const plnGainLoss = formatCurrency(
            toPln(sale.totalGainLoss, sale.currencyCode, sale.exchangeRate),
            'PLN'
          );
          const isNegativeGainLoss = (sale.totalGainLoss ?? 0) < 0;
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
                    {sale.productName || t('degiroUnknownProduct')}
                  </h3>
                  <p className="text-sm text-light-700 dark:text-gray-400">
                    {sale.productIsin || '—'}
                  </p>
                </div>
                <div className="text-right w-fit flex flex-col items-end gap-1">
                  <p className="text-sm font-semibold text-light-700 dark:text-gray-400">
                    {t('degiroSoldOn')}
                  </p>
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
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroSoldQuantity')}</p>
                      <p className="text-lg font-bold text-dark-900 dark:text-white">{sale.quantity ?? '—'}</p>
                    </div>
                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroSellPricePerUnit')}</p>
                      <p className="text-sm font-bold text-dark-900 dark:text-white">{originalPrice}</p>
                      <p className="text-xs text-light-700 dark:text-gray-400">{plnPrice}</p>
                    </div>
                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroSaleTotalAmount')}</p>
                      <p className="text-sm font-bold text-dark-900 dark:text-white">{originalAmount}</p>
                      <p className="text-xs text-light-700 dark:text-gray-400">{plnAmount}</p>
                    </div>
                    <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroTotalGainLoss')}</p>
                      <p className="text-sm font-bold text-dark-900 dark:text-white">{originalGainLoss}</p>
                      <p className="text-xs text-light-700 dark:text-gray-400">{plnGainLoss}</p>
                    </div>
                  </div>

                  <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40">
                    <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroExchangeRate')}</p>
                    <p className="text-sm font-semibold text-dark-900 dark:text-white">
                      {sale.exchangeRate && sale.exchangeRate.rate
                        ? `${sale.exchangeRate.currencyCode}/PLN: ${sale.exchangeRate.rate}`
                        : '—'}
                    </p>
                    <p className="text-xs text-light-700 dark:text-gray-400 mt-1">
                      {t('degiroRateDate')}: {formatDate(sale.exchangeRate?.rateDate ?? null)}
                    </p>
                  </div>

                  <div className="space-y-3">
                    <h4 className="text-lg font-black text-dark-900 dark:text-primary-300">{t('degiroPurchaseLotsTitle')}</h4>
                    {sale.allocations.length === 0 && (
                      <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40 text-sm text-light-700 dark:text-gray-300">
                        {t('degiroNoPurchaseLots')}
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
                      const originalLotGainLoss = formatCurrency(allocation.totalGainLoss, sale.currencyCode);
                      const plnLotGainLoss = formatCurrency(
                        toPln(allocation.totalGainLoss, sale.currencyCode, sale.exchangeRate),
                        'PLN'
                      );

                      return (
                        <div
                          key={`${sale.transactionDate}-${allocation.purchaseDate}-${allocationIndex}`}
                          className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-4 bg-white/30 dark:bg-dark-900/40"
                        >
                          <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-4">
                            <div>
                              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroPurchasedOn')}</p>
                              <p className="text-sm font-semibold text-dark-900 dark:text-white">{formatDate(allocation.purchaseDate)}</p>
                            </div>
                            <div>
                              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroAllocatedQuantity')}</p>
                              <p className="text-sm font-semibold text-dark-900 dark:text-white">{allocation.quantitySold}</p>
                            </div>
                            <div>
                              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroPurchasePricePerUnit')}</p>
                            <p className="text-sm font-semibold text-dark-900 dark:text-white">{originalPurchasePrice}</p>
                            <p className="text-xs text-light-700 dark:text-gray-400">{plnPurchasePrice}</p>
                            </div>
                            <div>
                              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiroLotGainLoss')}</p>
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
      </div>

      {isImportModalOpen && (
        <div className="fixed inset-0 z-[9999] flex items-center justify-center p-4 bg-black/40 backdrop-blur-sm overflow-y-auto">
          <div className="w-full max-w-2xl rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-6 bg-white/95 dark:bg-dark-900/95 shadow-2xl space-y-4 my-auto">
            <div className="flex items-center justify-between gap-3">
              <h2 className="text-xl font-black text-dark-900 dark:text-primary-400">{t('degiroImportTitle')}</h2>
              <button
                type="button"
                onClick={() => setIsImportModalOpen(false)}
                className="px-4 py-2 rounded-lg text-sm font-bold text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60 transition-colors"
              >
                {t('degiroCloseModal')}
              </button>
            </div>

            <p className="text-sm text-light-700 dark:text-gray-400">{t('degiroImportHint')}</p>

            <div className="flex flex-col sm:flex-row gap-4 sm:items-center">
              <input
                type="file"
                accept=".csv,text/csv"
                onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                className="block w-full text-sm text-dark-700 dark:text-gray-300 file:mr-4 file:py-3 file:px-4 file:rounded-lg file:border-0 file:bg-light-200 dark:file:bg-dark-700 file:text-dark-800 dark:file:text-gray-200 file:font-semibold hover:file:bg-light-300 dark:hover:file:bg-dark-600"
              />
              <button
                type="button"
                onClick={handleImport}
                disabled={importLoading}
                className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50"
              >
                {importLoading ? t('processing') : t('degiroImportButton')}
              </button>
            </div>

            {importResult && (
              <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-green-800 dark:text-green-300 font-semibold">
                {importResult}
              </div>
            )}
          </div>
        </div>
      )}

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
