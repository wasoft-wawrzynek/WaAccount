import { useTranslation } from 'react-i18next';
import type { ComparisonInstallmentEvent } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';

interface Props {
  event: ComparisonInstallmentEvent;
  isPast: boolean;
}

export function ComparisonInstallmentRow({ event, isPast }: Props) {
  const { t } = useTranslation();

  const containerClass = [
    'px-4 md:px-5 py-3 rounded-2xl transition-all',
    isPast ? 'bg-slate-100/60 dark:bg-slate-900/35' : 'bg-white/35 dark:bg-dark-900/15',
  ].join(' ');

  const savings = event.costDifference;
  const savingsColor =
    savings > 0
      ? 'text-green-600 dark:text-green-400'
      : savings < 0
      ? 'text-red-600 dark:text-red-400'
      : 'text-dark-500 dark:text-gray-400';

  return (
    <div className={containerClass}>
      {/* Mobile: stacked layout, Desktop: grid */}
      <div className="flex flex-col gap-3 md:grid md:grid-cols-[64px_112px_1fr] md:items-start md:gap-x-4">
        {/* Number + date */}
        <div className="flex items-center gap-3 md:flex-col md:items-start md:gap-0.5">
          <div className="text-xs font-black uppercase tracking-[0.18em] text-dark-400 dark:text-gray-500">
            #{event.installmentNumber}
          </div>
          <div className="text-xs font-medium text-dark-500 dark:text-gray-400 md:mt-0.5">
            {formatDate(event.date)}
          </div>
        </div>

        {/* Comparison columns */}
        <div className="md:col-span-1 grid grid-cols-[1fr_auto_1fr] gap-x-2 gap-y-2">
          {/* Main column */}
          <div className="space-y-1">
            <p className="text-[10px] font-bold uppercase tracking-wide text-primary-600 dark:text-primary-400 truncate">
              {t('mortgage.comparison.main')}
            </p>
            <p className="text-sm font-bold text-dark-800 dark:text-gray-100">
              {formatCurrency(event.mainInstallmentAmount)}
            </p>
            <p className="text-xs text-dark-500 dark:text-gray-400">
              <span className="font-semibold text-dark-700 dark:text-gray-300">{formatCurrency(event.mainTotalPaid)}</span>
              <span className="text-[10px] ml-0.5">{t('mortgage.comparison.paid')}</span>
            </p>
            <p className="text-xs text-dark-500 dark:text-gray-400">
              <span className="font-semibold text-dark-700 dark:text-gray-300">{formatCurrency(event.mainRemainingPrincipal)}</span>
              <span className="text-[10px] ml-0.5">{t('mortgage.comparison.remaining')}</span>
            </p>
            <p className="text-xs font-bold text-dark-800 dark:text-gray-200">
              ={formatCurrency(event.mainTotalCost)}
            </p>
          </div>

          {/* Divider */}
          <div className="flex items-center justify-center">
            <div className="w-px h-full bg-light-300 dark:bg-dark-700" />
          </div>

          {/* Scenario column */}
          <div className="space-y-1">
            <p className="text-[10px] font-bold uppercase tracking-wide text-amber-600 dark:text-amber-400 truncate">
              {t('mortgage.comparison.scenario')}
            </p>
            <p className="text-sm font-bold text-dark-800 dark:text-gray-100">
              {formatCurrency(event.scenarioInstallmentAmount)}
            </p>
            <p className="text-xs text-dark-500 dark:text-gray-400">
              <span className="font-semibold text-dark-700 dark:text-gray-300">{formatCurrency(event.scenarioTotalPaid)}</span>
              <span className="text-[10px] ml-0.5">{t('mortgage.comparison.paid')}</span>
            </p>
            <p className="text-xs text-dark-500 dark:text-gray-400">
              <span className="font-semibold text-dark-700 dark:text-gray-300">{formatCurrency(event.scenarioRemainingPrincipal)}</span>
              <span className="text-[10px] ml-0.5">{t('mortgage.comparison.remaining')}</span>
            </p>
            <p className="text-xs font-bold text-dark-800 dark:text-gray-200">
              ={formatCurrency(event.scenarioTotalCost)}
            </p>
          </div>
        </div>

        {/* Difference */}
        <div className="flex items-center gap-2 md:flex-col md:items-end md:justify-start md:pt-5">
          <span className="text-[10px] font-bold uppercase tracking-wide text-dark-400 dark:text-gray-500">
            {t('mortgage.comparison.difference')}
          </span>
          <span className={`text-sm font-black ${savingsColor}`}>
            {savings > 0 ? '+' : ''}{formatCurrency(savings)}
          </span>
        </div>
      </div>
    </div>
  );
}
