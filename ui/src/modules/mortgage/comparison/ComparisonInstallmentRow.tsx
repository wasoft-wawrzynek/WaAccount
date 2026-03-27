import { useTranslation } from 'react-i18next';
import type { ComparisonRow } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';
import { DualValueCell } from './DualValueCell';

interface Props {
  row: ComparisonRow;
  costDifferenceChange: number;
}

export function ComparisonInstallmentRow({ row, costDifferenceChange }: Props) {
  const { t } = useTranslation();

  const mainEnded = row.mainInstallmentAmount === null && row.mainRemainingPrincipal === 0;
  const altEnded = row.altInstallmentAmount === null && row.altRemainingPrincipal === 0;

  const saving = row.costDifference;
  const savingClass = saving < 0
    ? 'text-green-600 dark:text-green-400'
    : saving > 0
    ? 'text-red-500 dark:text-red-400'
    : 'text-dark-500 dark:text-gray-500';

  return (
    <div className="px-3 md:px-4 py-3 rounded-xl bg-white/35 dark:bg-dark-900/15">
      {/* Mobile layout: stacked card */}
      <div className="md:hidden">
        <div className="flex items-center justify-between mb-2">
          <div className="flex items-center gap-2">
            <span className="text-xs font-black uppercase tracking-widest text-dark-400 dark:text-gray-500">
              #{row.installmentNumber}
            </span>
            <span className="text-xs font-medium text-dark-600 dark:text-gray-300">
              {formatDate(row.date)}
            </span>
          </div>
          <div className="text-right">
            <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500 mb-0.5">
              {t('mortgage.comparison.saving')}
            </div>
            <div className={`text-sm font-bold ${savingClass}`}>
              {saving > 0 ? '+' : ''}{formatCurrency(saving)}
            </div>
          </div>
        </div>
        <div className="grid grid-cols-2 gap-2 text-xs">
          <DualValueCell
            mainValue={row.mainInstallmentAmount}
            altValue={row.altInstallmentAmount}
            label={t('mortgage.comparison.installmentLabel')}
            mainEnded={mainEnded}
            altEnded={altEnded}
          />
          <DualValueCell
            mainValue={row.mainTotalCost}
            altValue={row.altTotalCost}
            label={t('mortgage.comparison.totalCostLabel')}
            mainEnded={mainEnded}
            altEnded={altEnded}
          />
        </div>
      </div>

      {/* Desktop layout: full grid */}
      <div className="hidden md:grid grid-cols-[48px_80px_1fr_16px_1fr_auto_1fr_auto_1fr_minmax(80px,auto)] gap-x-3 items-center text-sm">
        <div className="text-xs font-black uppercase tracking-widest text-dark-400 dark:text-gray-500">
          #{row.installmentNumber}
        </div>
        <div className="font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(row.date)}
        </div>

        <DualValueCell
          mainValue={row.mainInstallmentAmount}
          altValue={row.altInstallmentAmount}
          label={t('mortgage.comparison.installmentLabel')}
          mainEnded={mainEnded}
          altEnded={altEnded}
        />

        <div />

        <DualValueCell
          mainValue={row.mainTotalPaid}
          altValue={row.altTotalPaid}
          label={t('mortgage.comparison.totalPaid')}
          mainEnded={mainEnded}
          altEnded={altEnded}
        />

        <div className="text-dark-300 dark:text-gray-600 font-bold text-base self-center select-none">+</div>

        <DualValueCell
          mainValue={row.mainRemainingPrincipal}
          altValue={row.altRemainingPrincipal}
          label={t('mortgage.comparison.remainingLabel')}
          mainEnded={mainEnded}
          altEnded={altEnded}
        />

        <div className="text-dark-300 dark:text-gray-600 font-bold text-base self-center select-none">=</div>

        <DualValueCell
          mainValue={row.mainTotalCost}
          altValue={row.altTotalCost}
          label={t('mortgage.comparison.totalCostLabel')}
          mainEnded={mainEnded}
          altEnded={altEnded}
        />

        <div className="text-right">
          <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500 mb-0.5">
            {t('mortgage.comparison.saving')}
          </div>
          <div className="flex items-baseline justify-end gap-1.5">
            <div className={`font-bold ${savingClass}`}>
              {saving > 0 ? '+' : ''}{formatCurrency(saving)}
            </div>
            {costDifferenceChange !== 0 && (
              <div className={`text-xs ${
                costDifferenceChange < 0
                  ? 'text-emerald-500 dark:text-emerald-400'
                  : 'text-orange-500 dark:text-orange-400'
              }`}>
                ({costDifferenceChange > 0 ? '+' : ''}{formatCurrency(costDifferenceChange)})
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
