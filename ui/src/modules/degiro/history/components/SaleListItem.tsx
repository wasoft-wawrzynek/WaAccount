import { useTranslation } from 'react-i18next';
import type { SaleDetails } from '../../../../api';
import { formatCurrency, formatDate, formatDateTime, toPln } from '../../shared/helpers';

type SaleListItemProps = {
  sale: SaleDetails;
  saleIndex: number;
  isExpanded: boolean;
  onToggle: () => void;
};

export function SaleListItem({ sale, saleIndex, isExpanded, onToggle }: SaleListItemProps) {
  const { t } = useTranslation();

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

  return (
    <div
      key={`${sale.productIsin ?? sale.productName ?? 'sale'}-${sale.transactionDate}-${saleIndex}`}
      className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/20 dark:border-primary-500/20 backdrop-blur-sm rounded-2xl overflow-hidden"
    >
      <button
        type="button"
        onClick={onToggle}
        className="w-full text-left p-3 sm:p-6 hover:bg-light-100/70 dark:hover:bg-black/70 transition-colors flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 sm:gap-4"
      >
        <div className="flex-1 min-w-0">
          <h3 className="truncate text-lg sm:text-xl font-black text-dark-900 dark:text-primary-300">
            {sale.productName || t('degiro.common.unknownProduct')}
          </h3>
          <p className="text-xs sm:text-sm text-light-700 dark:text-gray-400 truncate">{sale.productIsin || '—'}</p>
        </div>
        <div className="grid grid-cols-2 sm:flex sm:items-center gap-2 sm:gap-4 w-full sm:w-auto">
          <div className="text-left sm:text-right">
            <p className="text-xs font-semibold text-light-700 dark:text-gray-400 truncate">{t('degiro.sales.soldOn')}</p>
            <p className="text-xs sm:text-base font-bold text-dark-900 dark:text-white truncate">{formatDateTime(sale.transactionDate)}</p>
          </div>
          <div className={`px-2 sm:px-2.5 py-1 rounded-lg border ${gainLossIndicatorClass} text-right`}>
            <p className="text-xs sm:text-sm font-bold leading-tight">{originalGainLoss}</p>
            <p className="text-[10px] sm:text-xs font-semibold leading-tight mt-0.5">{plnGainLoss}</p>
          </div>
        </div>
        <div className="hidden sm:flex items-center">
          <svg
            className={`w-5 h-5 sm:w-7 sm:h-7 text-primary-500 transition-transform ${isExpanded ? 'rotate-180' : ''}`}
            fill="none"
            viewBox="0 0 24 24"
            stroke="currentColor"
          >
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 14l-7 7m0 0l-7-7m7 7V3" />
          </svg>
        </div>
      </button>

      {isExpanded && (
        <div className="px-3 sm:px-6 pb-3 sm:pb-6 space-y-3 sm:space-y-5 border-t border-primary-600/20 dark:border-primary-500/20 pt-3 sm:pt-5">
          <div className="grid grid-cols-2 sm:grid-cols-2 lg:grid-cols-4 gap-2 sm:gap-4">
            <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40">
              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400 truncate">{t('degiro.sales.soldQuantity')}</p>
              <p className="text-base sm:text-lg font-bold text-dark-900 dark:text-white mt-1 sm:mt-2">{sale.quantity ?? '—'}</p>
            </div>
            <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40">
              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400 truncate">{t('degiro.sales.sellPricePerUnit')}</p>
              <p className="text-sm font-bold text-dark-900 dark:text-white mt-1 sm:mt-2">{originalPrice}</p>
              <p className="text-xs text-light-700 dark:text-gray-400">{plnPrice}</p>
            </div>
            <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40">
              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400 truncate">{t('degiro.sales.saleTotalAmount')}</p>
              <p className="text-sm font-bold text-dark-900 dark:text-white mt-1 sm:mt-2">{originalAmount}</p>
              <p className="text-xs text-light-700 dark:text-gray-400">{plnAmount}</p>
            </div>
            <div className={`rounded-xl border ${gainLossIndicatorClass.split(' ').slice(0, 4).join(' ')} p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40`}>
              <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400 truncate">{t('degiro.sales.totalGainLoss')}</p>
              <p className="text-sm font-bold text-dark-900 dark:text-white mt-1 sm:mt-2">{originalGainLoss}</p>
              <p className="text-xs text-light-700 dark:text-gray-400">{plnGainLoss}</p>
            </div>
          </div>

          <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40">
            <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.exchangeRate')}</p>
            <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1 sm:mt-2">
              {sale.exchangeRate && sale.exchangeRate.rate
                ? `${sale.exchangeRate.currencyCode}/PLN: ${sale.exchangeRate.rate}`
                : '—'}
            </p>
            <p className="text-xs text-light-700 dark:text-gray-400 mt-1">
              {t('degiro.common.rateDate')}: {formatDate(sale.exchangeRate?.publishDate ?? null)}
            </p>
          </div>

          <div className="space-y-3">
            <h4 className="text-base sm:text-lg font-black text-dark-900 dark:text-primary-300">{t('degiro.sales.purchaseLots.title')}</h4>
            {sale.allocations.length === 0 && (
              <div className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40 text-sm text-light-700 dark:text-gray-300">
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
                  className="rounded-xl border border-primary-600/20 dark:border-primary-500/20 p-3 sm:p-4 bg-white/30 dark:bg-dark-900/40"
                >
                  <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5 gap-2 sm:gap-4">
                    <div>
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.purchasedOn')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1">{formatDateTime(allocation.purchaseDate)}</p>
                    </div>
                    <div>
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.allocatedQuantity')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1">{allocation.quantitySold}</p>
                    </div>
                    <div>
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.purchasePricePerUnit')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1">{originalPurchasePrice}</p>
                      <p className="text-xs text-light-700 dark:text-gray-400">{plnPurchasePrice}</p>
                    </div>
                    <div className="hidden xl:block">
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.common.exchangeRate')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1">{purchaseExchangeRateValue}</p>
                      <p className="text-xs text-light-700 dark:text-gray-400">{t('degiro.common.rateDate')}: {purchaseExchangeRateDate}</p>
                    </div>
                    <div>
                      <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">{t('degiro.sales.purchaseLots.lotGainLoss')}</p>
                      <p className="text-sm font-semibold text-dark-900 dark:text-white mt-1">{originalLotGainLoss}</p>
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
}
