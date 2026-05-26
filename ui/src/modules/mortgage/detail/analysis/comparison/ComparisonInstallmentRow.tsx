import { useTranslation } from 'react-i18next';
import type { ComparisonRow } from '../../../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../../../shared/helpers';
import { DiffBadge } from './DiffBadge';
import { DualValueCell } from './DualValueCell';

interface Props {
  row: ComparisonRow;
  costDifferenceChange: number;
  isExpanded: boolean;
  onToggle: () => void;
}

export function ComparisonInstallmentRow({ row, costDifferenceChange, isExpanded, onToggle }: Props) {
  const { t } = useTranslation();

  const mainEnded = row.mainInstallmentAmount === null && row.mainRemainingPrincipal === 0;
  const altEnded = row.altInstallmentAmount === null && row.altRemainingPrincipal === 0;

  const installmentDiff = (row.mainInstallmentAmount ?? 0) - (row.altInstallmentAmount ?? 0);
  const paidDiff = row.mainTotalPaid - row.altTotalPaid;
  const balanceDiff = row.mainRemainingPrincipal - row.altRemainingPrincipal;
  const costDiff = row.costDifference;

  const costDiffClass = costDiff < 0
    ? 'text-green-600 dark:text-green-400'
    : costDiff > 0
      ? 'text-red-500 dark:text-red-400'
      : 'text-dark-500 dark:text-gray-500';

  return (
    <div
      className={`rounded-xl bg-white/35 dark:bg-dark-900/15 transition-all cursor-pointer ${isExpanded ? 'ring-1 ring-primary-500/30 dark:ring-primary-400/20' : 'hover:bg-white/50 dark:hover:bg-dark-900/25'}`}
      onClick={onToggle}
    >
      {/* Collapsed header — always visible */}
      <div className="px-3 md:px-4 py-3">
        <div className="flex items-center gap-3 md:gap-4">
          <div className="flex items-center gap-2 shrink-0">
            <span className="text-xs font-black uppercase tracking-widest text-dark-400 dark:text-gray-500">
              #{row.installmentNumber}
            </span>
            <span className="text-xs font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
              {formatDate(row.date)}
            </span>
          </div>

          <div className="flex-1 flex items-center justify-evenly overflow-x-auto">
            <DiffBadge value={installmentDiff} label={t('mortgage.comparison.installmentLabel')} />
            <DiffBadge value={paidDiff} label={t('mortgage.comparison.totalPaid')} />
            <DiffBadge value={balanceDiff} label={t('mortgage.comparison.remainingLabel')} />
          </div>

          <div className="shrink-0 text-right min-w-[80px]">
            <div className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500 mb-0.5">
              {t('mortgage.comparison.totalCostLabel')}
            </div>
            <div className="flex items-baseline justify-end gap-1.5">
              <span className={`text-sm font-bold tabular-nums ${costDiffClass}`}>
                {costDiff > 0 ? '+' : ''}{formatCurrency(costDiff)}
              </span>
              {costDifferenceChange !== 0 && (
                <span className={`text-xs ${
                  costDifferenceChange < 0
                    ? 'text-emerald-500 dark:text-emerald-400'
                    : 'text-orange-500 dark:text-orange-400'
                }`}>
                  ({costDifferenceChange > 0 ? '+' : ''}{formatCurrency(costDifferenceChange)})
                </span>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Expanded detail */}
      {isExpanded && (
        <div className="px-3 md:px-4 pb-3 border-t border-dark-200/40 dark:border-slate-700/40">
          <div className="pt-3 mb-2">
            <span className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500">
              {t('mortgage.comparison.details')}
            </span>
          </div>

          {/* Mobile */}
          <div className="md:hidden grid grid-cols-2 gap-2 text-xs">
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

          {/* Desktop */}
          <div className="hidden md:grid grid-cols-[1fr_16px_1fr_auto_1fr_auto_1fr] gap-x-3 items-center text-sm">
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
          </div>
        </div>
      )}
    </div>
  );
}
