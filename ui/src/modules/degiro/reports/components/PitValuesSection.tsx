import { useTranslation } from 'react-i18next';
import type { PitYearSummary } from '../../../../api';
import { formatCurrency } from '../../shared/helpers';

type PitValuesSectionProps = {
  loading: boolean;
  summary: PitYearSummary | null;
  calculatedTaxDeductibleCosts: number | null;
};

export function PitValuesSection({
  loading,
  summary,
  calculatedTaxDeductibleCosts,
}: PitValuesSectionProps) {
  const { t } = useTranslation();

  return (
    <section className="space-y-4">
      <div className="space-y-1">
        <h3 className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
          {t('degiro.reports.taxValuesTitle')}
        </h3>
        <p className="text-sm text-light-700 dark:text-gray-400">{t('degiro.reports.taxValuesHint')}</p>
      </div>

      {loading ? (
        <p className="text-sm font-semibold text-dark-900 dark:text-gray-200">
          {t('degiro.reports.loadingTaxValues')}
        </p>
      ) : summary ? (
        <div className="space-y-4">
          <div className="space-y-2">
            <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
              {t('degiro.reports.breakdownTitle')}
            </p>

            <dl className="divide-y divide-light-300 dark:divide-dark-700">
              <div className="py-2 flex items-center justify-between gap-3">
                <dt className="text-sm text-light-700 dark:text-gray-300">
                  {t('degiro.reports.components.salesRevenue')}
                </dt>
                <dd className="text-sm font-bold text-dark-900 dark:text-white">
                  {formatCurrency(summary.salesRevenuePln, 'PLN')}
                </dd>
              </div>

              <div className="py-2 flex items-center justify-between gap-3">
                <dt className="text-sm text-light-700 dark:text-gray-300">
                  {t('degiro.reports.components.salesCost')}
                </dt>
                <dd className="text-sm font-bold text-dark-900 dark:text-white">
                  {formatCurrency(summary.salesCostPln, 'PLN')}
                </dd>
              </div>

              <div className="py-2 flex items-center justify-between gap-3">
                <dt className="text-sm text-light-700 dark:text-gray-300">
                  {t('degiro.reports.components.transactionFees')}
                </dt>
                <dd className="text-sm font-bold text-dark-900 dark:text-white">
                  {formatCurrency(summary.transactionFeesPln, 'PLN')}
                </dd>
              </div>

              <div className="py-2 flex items-center justify-between gap-3">
                <dt className="text-sm text-light-700 dark:text-gray-300">
                  {t('degiro.reports.components.dividendsTotal')}
                </dt>
                <dd className="text-sm font-bold text-dark-900 dark:text-white">
                  {formatCurrency(summary.dividendsTotalPln, 'PLN')}
                </dd>
              </div>
            </dl>

            <div className="space-y-1 pt-1 text-xs text-light-700 dark:text-gray-400">
              <p>
                {t('degiro.reports.formulas.taxDeductibleCosts', {
                  salesCost: formatCurrency(summary.salesCostPln, 'PLN'),
                  fees: formatCurrency(summary.transactionFeesPln, 'PLN'),
                  total: formatCurrency(calculatedTaxDeductibleCosts, 'PLN'),
                })}
              </p>
              <p>
                {t('degiro.reports.formulas.dividendTax', {
                  dividends: formatCurrency(summary.dividendsTotalPln, 'PLN'),
                  tax: formatCurrency(summary.dividendTaxPln, 'PLN'),
                })}
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-3 gap-3 pt-1">
            <div className="p-4 rounded-xl bg-primary-500/10 dark:bg-primary-500/10">
              <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
                {t('degiro.reports.pitFields.revenueTitle')}
              </p>
              <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
                {t('degiro.reports.pitFields.revenueField')}
              </p>
              <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
                {formatCurrency(summary.salesRevenuePln, 'PLN')}
              </p>
            </div>

            <div className="p-4 rounded-xl bg-primary-500/10 dark:bg-primary-500/10">
              <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
                {t('degiro.reports.pitFields.costsTitle')}
              </p>
              <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
                {t('degiro.reports.pitFields.costsField')}
              </p>
              <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
                {formatCurrency(summary.taxDeductibleCostsPln, 'PLN')}
              </p>
            </div>

            <div className="p-4 rounded-xl bg-primary-500/10 dark:bg-primary-500/10">
              <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
                {t('degiro.reports.pitFields.dividendTaxTitle')}
              </p>
              <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
                {t('degiro.reports.pitFields.dividendTaxField')}
              </p>
              <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
                {formatCurrency(summary.dividendTaxPln, 'PLN')}
              </p>
            </div>
          </div>
        </div>
      ) : (
        <p className="text-sm font-semibold text-dark-800 dark:text-gray-300">{t('degiro.reports.noTaxData')}</p>
      )}
    </section>
  );
}
