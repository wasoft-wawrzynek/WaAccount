import { useTranslation } from 'react-i18next';
import { Pie, PieChart, Sector, Tooltip, type PieSectorShapeProps, type TooltipContentProps } from 'recharts';
import { ChartTooltipCard } from '../../../../components/charts/ChartTooltipCard';
import { useChartColors } from '../../../../components/charts/chartTheme';
import { formatCurrency } from '../../shared/helpers';
import { useShareFormatter } from '../../shared/useShareFormatter';

export interface PieSlice {
  id: string;
  label: string;
  valuePln: number;
  share: number;
  color: string;
}

const SIZE = 208;
const OUTER_RADIUS = 100;
const INNER_RADIUS = 62;
/** ~2px gap between slices at the outer edge. */
const SLICE_GAP_DEGREES = 1.2;
const HOVER_GROWTH = 4;

interface Props {
  title: string;
  slices: PieSlice[];
}

/**
 * Donut of a dimension's shares. The category list beside it is its legend and table view,
 * so every value stays readable without hovering.
 */
export function DiversificationPieChart({ title, slices }: Props) {
  const { t } = useTranslation();
  const colors = useChartColors();
  const visibleSlices = slices.filter((slice) => slice.valuePln > 0);
  const isEmpty = visibleSlices.length === 0;
  const data = isEmpty
    ? [{ id: 'empty', label: '', valuePln: 1, share: 1, fill: colors.neutral }]
    : visibleSlices.map((slice) => ({ ...slice, fill: slice.color }));

  return (
    <div className="mx-auto w-full max-w-[15rem]">
      <div role="img" aria-label={t('investments.analysis.diversification.chart.ariaLabel', { title })} className="mx-auto w-fit">
        <PieChart width={SIZE} height={SIZE} accessibilityLayer={false}>
          <Pie
            data={data}
            dataKey="valuePln"
            nameKey="label"
            innerRadius={INNER_RADIUS}
            outerRadius={OUTER_RADIUS}
            startAngle={90}
            endAngle={-270}
            paddingAngle={visibleSlices.length > 1 ? SLICE_GAP_DEGREES : 0}
            stroke="none"
            isAnimationActive={false}
            // The hovered slice grows slightly so the reader sees which one the tooltip describes.
            shape={({ isActive, ...props }: PieSectorShapeProps) => (
              <Sector {...props} outerRadius={(props.outerRadius ?? OUTER_RADIUS) + (isActive && !isEmpty ? HOVER_GROWTH : 0)} />
            )}
          />
          {isEmpty ? null : (
            <Tooltip content={(props: TooltipContentProps) => <SliceTooltip {...props} />} />
          )}
        </PieChart>
      </div>

      {isEmpty ? (
        <p className="mt-2 text-center text-xs text-dark-500 dark:text-dark-400 italic">
          {t('investments.analysis.diversification.chart.empty')}
        </p>
      ) : null}
    </div>
  );
}

function SliceTooltip({ active, payload }: TooltipContentProps) {
  const formatShare = useShareFormatter();

  if (!active || payload.length === 0) {
    return null;
  }

  const slice = payload[0].payload as PieSlice;
  return (
    <ChartTooltipCard
      rows={[{
        key: slice.id,
        label: slice.label,
        value: `${formatShare(slice.share)} · ${formatCurrency(slice.valuePln)}`,
        color: slice.color,
      }]}
    />
  );
}
