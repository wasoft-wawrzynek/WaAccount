import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import type { ScenarioComparison } from '../../../../../api/mortgage/models';
import { formatCurrency } from '../../../shared/helpers';

interface Props {
  comparison: ScenarioComparison;
}

export function ComparisonSummaryCard({ comparison }: Props) {
  const { t } = useTranslation();

  const summary = useMemo(() => {
    const rows = comparison.rows;
    if (rows.length === 0) return null;

    const today = new Date();
    today.setHours(0, 0, 0, 0);

    const currentRow =
      [...rows].reverse().find((r) => new Date(r.date) <= today) ?? rows[0];

    const lastRow = rows[rows.length - 1];

    return {
      mainInstallment: currentRow.mainInstallmentAmount,
      altInstallment: currentRow.altInstallmentAmount,
      installmentDiff:
        (currentRow.mainInstallmentAmount ?? 0) - (currentRow.altInstallmentAmount ?? 0),
      mainCurrentCost: currentRow.mainTotalCost,
      altCurrentCost: currentRow.altTotalCost,
      currentCostDiff: currentRow.mainTotalCost - currentRow.altTotalCost,
      mainFinalCost: lastRow.mainTotalCost,
      altFinalCost: lastRow.altTotalCost,
      finalCostDiff: lastRow.mainTotalCost - lastRow.altTotalCost,
    };
  }, [comparison]);

  if (!summary) return null;

  const mainLabel = t('mortgage.comparison.mainScenario');
  const altLabel = comparison.altScenarioName;

  const items: {
    label: string;
    mainValue: number | null;
    altValue: number | null;
    diff: number;
  }[] = [
    {
      label: t('mortgage.comparison.summary.currentInstallment'),
      mainValue: summary.mainInstallment,
      altValue: summary.altInstallment,
      diff: summary.installmentDiff,
    },
    {
      label: t('mortgage.comparison.summary.currentCost'),
      mainValue: summary.mainCurrentCost,
      altValue: summary.altCurrentCost,
      diff: summary.currentCostDiff,
    },
    {
      label: t('mortgage.comparison.summary.estimatedFinalCost'),
      mainValue: summary.mainFinalCost,
      altValue: summary.altFinalCost,
      diff: summary.finalCostDiff,
    },
  ];

  return (
    <div className="rounded-xl border border-dark-200/70 dark:border-slate-700/80 bg-white/45 dark:bg-slate-900/35 p-3 md:p-4">
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 sm:gap-6">
        {items.map((item) => {
          const diffBg =
            item.diff < 0
              ? 'bg-green-50 dark:bg-green-950/40 text-green-700 dark:text-green-400'
              : item.diff > 0
                ? 'bg-red-50 dark:bg-red-950/40 text-red-600 dark:text-red-400'
                : 'bg-dark-50 dark:bg-dark-800/40 text-dark-500 dark:text-gray-500';

          return (
            <div key={item.label} className="flex flex-col gap-2">
              <div className="text-[11px] font-black uppercase tracking-[0.12em] text-dark-700 dark:text-slate-300">
                {item.label}
              </div>
              <div className={`rounded-lg px-3 py-2 text-center ${diffBg}`}>
                <span className="text-lg md:text-xl font-black tabular-nums">
                  {item.diff > 0 ? '+' : ''}{formatCurrency(item.diff)}
                </span>
              </div>
              <div className="relative grid grid-cols-2 grid-rows-2">
                <div className="col-start-1 row-start-1 flex flex-col items-end pr-2 pb-0.5">
                  <span className="text-[10px] font-semibold uppercase tracking-wider text-dark-400 dark:text-gray-500">{mainLabel}</span>
                  <span className="text-xs md:text-sm font-semibold tabular-nums text-dark-800 dark:text-white">
                    {item.mainValue !== null ? formatCurrency(item.mainValue) : '—'}
                  </span>
                </div>
                <span className="col-start-2 row-start-1" />
                <span className="col-start-1 row-start-2" />
                <div className="col-start-2 row-start-2 flex flex-col items-start pl-2 pt-0.5">
                  <span className="text-[10px] font-semibold uppercase tracking-wider text-dark-400 dark:text-gray-500">{altLabel}</span>
                  <span className="text-xs md:text-sm font-semibold tabular-nums text-dark-500 dark:text-gray-400">
                    {item.altValue !== null ? formatCurrency(item.altValue) : '—'}
                  </span>
                </div>
                <svg className="absolute inset-0 w-full h-full pointer-events-none" preserveAspectRatio="none">
                  <line x1="35%" y1="75%" x2="65%" y2="25%" className="stroke-dark-300/40 dark:stroke-gray-600/40" strokeWidth="1.5" />
                </svg>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
