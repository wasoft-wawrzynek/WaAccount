import { useTranslation } from 'react-i18next';
import type { ComparisonRow } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';
import { ScenarioCell } from './ScenarioCell';

interface Props {
  row: ComparisonRow;
  costDifferenceChange: number;
}

export function ComparisonInstallmentRow({ row, costDifferenceChange }: Props) {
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

      <ScenarioCell
        installmentAmount={row.mainInstallmentAmount}
        totalPaid={row.mainTotalPaid}
        remainingPrincipal={row.mainRemainingPrincipal}
        totalCost={row.mainTotalCost}
        ended={mainEnded}
      />

      <ScenarioCell
        installmentAmount={row.altInstallmentAmount}
        totalPaid={row.altTotalPaid}
        remainingPrincipal={row.altRemainingPrincipal}
        totalCost={row.altTotalCost}
        ended={altEnded}
      />

      {/* Difference column */}
      <div className="text-right">
        <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500 mb-0.5">
          {t('mortgage.comparison.saving')}
        </div>
        <div className="flex items-baseline justify-end gap-1.5">
          <div className={`font-bold ${savingClass}`}>
            {saving > 0 ? '+' : ''}{formatCurrency(saving)}
          </div>
          {costDifferenceChange !== 0 && (
            <div className={`text-[10px] md:text-xs ${
              costDifferenceChange > 0
                ? 'text-emerald-500 dark:text-emerald-400'
                : 'text-orange-500 dark:text-orange-400'
            }`}>
              ({costDifferenceChange > 0 ? '+' : ''}{formatCurrency(costDifferenceChange)})
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
