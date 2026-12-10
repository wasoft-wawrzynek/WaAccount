import { useTranslation } from 'react-i18next';
import { useChartColors, type ChartColors } from '../../../../components/charts/chartTheme';
import { Panel } from '../../../../components/ui/Panel';
import { MAIN_CURRENCY_CODE } from '../../shared/currency';
import { formatApproximatePln, formatCurrency } from '../../shared/helpers';
import { useShareFormatter } from '../../shared/useShareFormatter';
import type { Dimension, DimensionCategory } from './dimensions';
import { DiversificationPieChart, type PieSlice } from './DiversificationPieChart';

/** More slices than this stop reading as part-to-whole; the rest fold into one "other" slice. */
const MAX_SLICES = 6;

export function DimensionCard({ dimension }: { dimension: Dimension }) {
  const { t } = useTranslation();
  const colors = useChartColors();
  const categoryColors = getCategoryColors(dimension.categories.length, colors);
  const slices = toSlices(dimension.categories, categoryColors, t('investments.analysis.diversification.chart.other'));

  return (
    <Panel title={dimension.title}>
      <div className="grid grid-cols-1 lg:grid-cols-[220px_minmax(0,1fr)] gap-8 lg:gap-10 items-start">
        <DiversificationPieChart title={dimension.title} slices={slices} />

        <div className="min-w-0 space-y-4">
          {dimension.categories.map((category, index) => (
            <CategoryBreakdown key={category.id} category={category} color={categoryColors[index]} />
          ))}
        </div>
      </div>
    </Panel>
  );
}

function CategoryBreakdown({ category, color }: { category: DimensionCategory; color: string }) {
  const { t } = useTranslation();
  const formatShare = useShareFormatter();

  return (
    <article className="space-y-2 pb-3 border-b border-dark-200/70 dark:border-dark-700/70 last:border-b-0 last:pb-0">
      <div className="flex items-start justify-between gap-3 mb-3">
        <div className="flex items-center gap-2 min-w-0">
          <span className="w-2.5 h-2.5 rounded-full shrink-0" style={{ backgroundColor: color }} aria-hidden="true" />
          <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{category.label}</p>
        </div>

        <div className="flex gap-2 items-baseline text-sm font-bold text-dark-900 dark:text-primary-500 whitespace-nowrap">
          <span className="text-xs text-dark-500 dark:text-dark-400">{formatCurrency(category.breakdown.valuePln)} -</span>
          {formatShare(category.breakdown.share)}
        </div>
      </div>

      {category.breakdown.accounts.length === 0 ? (
        <p className="text-xs text-dark-500 dark:text-dark-400 italic ml-5">
          {t('investments.analysis.diversification.category.empty')}
        </p>
      ) : (
        <div className="space-y-1.5">
          {category.breakdown.accounts.map((account) => {
            const approximateValue = account.currencyCode === MAIN_CURRENCY_CODE
              ? null
              : formatApproximatePln(account.approximateBalancePln);

            return (
              <div key={account.id} className="grid grid-cols-[minmax(0,1fr)_auto] gap-3 items-start ml-5">
                <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{account.name}</p>
                <div className="text-right">
                  <p className="text-xs font-semibold text-dark-800 dark:text-dark-100 whitespace-nowrap">
                    {formatCurrency(account.balance, account.currencyCode)}
                  </p>
                  {approximateValue ? (
                    <p className="text-[11px] whitespace-nowrap text-dark-500 dark:text-dark-400">{approximateValue}</p>
                  ) : null}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </article>
  );
}

/** Categorical slots in fixed order; when there are too many categories, the tail shares the neutral color. */
function getCategoryColors(count: number, colors: ChartColors): string[] {
  const coloredCount = count <= MAX_SLICES ? count : MAX_SLICES - 1;
  return Array.from({ length: count }, (_, index) => (index < coloredCount ? colors.series[index] : colors.neutral));
}

function toSlices(categories: DimensionCategory[], categoryColors: string[], otherLabel: string): PieSlice[] {
  const slices = categories.map((category, index) => ({
    id: category.id,
    label: category.label,
    valuePln: category.breakdown.valuePln,
    share: category.breakdown.share,
    color: categoryColors[index],
  }));

  if (slices.length <= MAX_SLICES) {
    return slices;
  }

  const folded = slices.slice(MAX_SLICES - 1);
  return [
    ...slices.slice(0, MAX_SLICES - 1),
    {
      id: 'other',
      label: otherLabel,
      valuePln: folded.reduce((sum, slice) => sum + slice.valuePln, 0),
      share: folded.reduce((sum, slice) => sum + slice.share, 0),
      color: folded[0].color,
    },
  ];
}
