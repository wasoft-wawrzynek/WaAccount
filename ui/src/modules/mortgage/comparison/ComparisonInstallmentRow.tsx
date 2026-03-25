import { useTranslation } from 'react-i18next';
import type { ComparisonRow } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';

interface Props {
  row: ComparisonRow;
}

export function ComparisonInstallmentRow({ row }: Props) {
  const { t } = useTranslation();

  const mainEnded = row.mainInstallmentAmount === null && row.mainRemainingPrincipal === 0;
  const altEnded = row.altInstallmentAmount === null && row.altRemainingPrincipal === 0;

  const saving = row.costDifference;
  const savingClass = saving > 0
    ? 'text-green-600 dark:text-green-400'
    : saving < 0
    ? 'text-red-500 dark:text-red-400'
    : 'text-dark-500 dark:text-gray-500';

  return (
    <div className="px-3 md:px-4 py-2.5 rounded-xl bg-white/35 dark:bg-dark-900/15 grid grid-cols-[56px_96px_1fr_1fr_minmax(80px,auto)] gap-x-3 md:gap-x-4 items-center text-xs md:text-sm">
      <div className="text-xs font-black uppercase tracking-widest text-dark-400 dark:text-gray-500">
        #{row.installmentNumber}
      </div>
      <div className="font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
        {formatDate(row.date)}
      </div>

      {/* Main scenario column */}
      <div className={`space-y-0.5 ${mainEnded ? 'opacity-40' : ''}`}>
        <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500">
          {t('mortgage.comparison.mainLabel')}
        </div>
        <div className="font-semibold text-dark-800 dark:text-gray-100">
          {formatCurrency(row.mainTotalPaid)}
        </div>
        <div className="text-dark-500 dark:text-gray-400">
          {t('mortgage.comparison.remaining')}: {formatCurrency(row.mainRemainingPrincipal)}
        </div>
        <div className="font-bold text-dark-900 dark:text-white">
          = {formatCurrency(row.mainTotalCost)}
        </div>
      </div>

      {/* Alt scenario column */}
      <div className={`space-y-0.5 ${altEnded ? 'opacity-40' : ''}`}>
        <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500">
          {t('mortgage.comparison.altLabel')}
        </div>
        <div className="font-semibold text-dark-800 dark:text-gray-100">
          {formatCurrency(row.altTotalPaid)}
        </div>
        <div className="text-dark-500 dark:text-gray-400">
          {t('mortgage.comparison.remaining')}: {formatCurrency(row.altRemainingPrincipal)}
        </div>
        <div className="font-bold text-dark-900 dark:text-white">
          = {formatCurrency(row.altTotalCost)}
        </div>
      </div>

      {/* Difference column */}
      <div className="text-right">
        <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500 mb-0.5">
          {t('mortgage.comparison.saving')}
        </div>
        <div className={`font-bold ${savingClass}`}>
          {saving > 0 ? '+' : ''}{formatCurrency(saving)}
        </div>
      </div>
    </div>
  );
}
