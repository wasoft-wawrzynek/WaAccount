import { useTranslation } from 'react-i18next';
import type { ProjectedScheduleResult } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';
import type { CurrentBaselineSummary } from './types';

export function ProjectionSummaryCards({
  result,
  baseline,
}: {
  result: ProjectedScheduleResult;
  baseline: CurrentBaselineSummary | null;
}) {
  const { t } = useTranslation();

  return (
    <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">{t('mortgage.projection.summary.payoffDate')}</p>
        <p className="text-lg font-black text-primary-700 dark:text-primary-400">
          {result.estimatedPayoffDate ? formatDate(result.estimatedPayoffDate) : '—'}
        </p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t('mortgage.projection.summary.currentBaseline')}: {baseline.payoffDate ? formatDate(baseline.payoffDate) : '—'})
          </p>
        )}
      </div>

      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">{t('mortgage.projection.summary.totalInterest')}</p>
        <p className="text-lg font-black text-dark-900 dark:text-gray-200">{formatCurrency(result.totalFutureInterest)}</p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t('mortgage.projection.summary.currentBaseline')}: {formatCurrency(baseline.futureInterest)})
          </p>
        )}
      </div>

      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4 col-span-2 sm:col-span-1">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">{t('mortgage.projection.summary.totalCost')}</p>
        <p className="text-lg font-black text-dark-900 dark:text-gray-200">
          {formatCurrency(result.totalFutureInstallmentCost + result.totalFutureOverpaymentCost)}
        </p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t('mortgage.projection.summary.currentBaseline')}: {formatCurrency(baseline.futureCost)})
          </p>
        )}
      </div>
    </div>
  );
}
