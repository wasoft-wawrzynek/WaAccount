import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import {
  CartesianGrid,
  Line,
  LineChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
  type TooltipContentProps,
} from 'recharts';
import type { ExternalFlowYearlyPoint } from '../../../../api/investments/models';
import { ChartTooltipCard } from '../../../../components/charts/ChartTooltipCard';
import { useChartColors } from '../../../../components/charts/chartTheme';
import { formatCurrency, getFormatLocale } from '../../shared/helpers';

const CHART_HEIGHT = 256;
const CHART_MARGIN = { top: 12, bottom: 4, left: 4 };
const X_AXIS_HEIGHT = 30;
/** End labels closer than this (in px) would overlap; the legend and tooltip carry the names then. */
const MIN_END_LABEL_GAP = 16;
const LABEL_CHAR_WIDTH = 7;

type SeriesKey = 'deposited' | 'netFlow';

interface Props {
  points: ExternalFlowYearlyPoint[];
}

/** Deposits and net flow per year, on one PLN axis. */
export function YearlyFlowsChart({ points }: Props) {
  const { t, i18n } = useTranslation();
  const colors = useChartColors();

  const series: { key: SeriesKey; name: string; color: string }[] = [
    { key: 'deposited', name: t('investments.analysis.external.chart.depositedSeries'), color: colors.series[0] },
    { key: 'netFlow', name: t('investments.analysis.external.chart.netFlowSeries'), color: colors.series[1] },
  ];

  const compactFormatter = useMemo(
    () => new Intl.NumberFormat(getFormatLocale(i18n.language), { notation: 'compact', maximumFractionDigits: 1 }),
    [i18n.language]
  );

  if (points.length === 0) {
    return <p className="text-sm text-dark-500 dark:text-dark-400 italic">{t('investments.analysis.external.chart.empty')}</p>;
  }

  const showEndLabels = !endLabelsCollide(points);
  const endLabelWidth = Math.max(...series.map((item) => item.name.length)) * LABEL_CHAR_WIDTH + 12;
  const lastIndex = points.length - 1;

  return (
    <div className="space-y-3">
      <ul className="flex flex-wrap items-center gap-4 text-xs font-semibold text-dark-700 dark:text-gray-300">
        {series.map((item) => (
          <li key={item.key} className="inline-flex items-center gap-2">
            <span className="w-4 h-0.5 rounded-full" style={{ backgroundColor: item.color }} aria-hidden="true" />
            {item.name}
          </li>
        ))}
      </ul>

      <div style={{ height: CHART_HEIGHT }}>
        <ResponsiveContainer width="100%" height="100%">
          <LineChart data={points} margin={{ ...CHART_MARGIN, right: showEndLabels ? endLabelWidth : 16 }}>
            <CartesianGrid vertical={false} stroke={colors.grid} strokeWidth={1} />
            <XAxis
              dataKey="year"
              height={X_AXIS_HEIGHT}
              tickLine={false}
              axisLine={{ stroke: colors.grid }}
              tick={{ fill: colors.axisText, fontSize: 11, fontWeight: 600 }}
              padding={{ left: 16, right: 16 }}
            />
            <YAxis
              width={56}
              tickLine={false}
              axisLine={false}
              tick={{ fill: colors.axisText, fontSize: 11, fontWeight: 600 }}
              tickFormatter={(value: number) => compactFormatter.format(value)}
            />
            <ReferenceLine y={0} stroke={colors.axisText} strokeOpacity={0.6} />
            <Tooltip
              cursor={{ stroke: colors.axisText, strokeWidth: 1 }}
              content={(props: TooltipContentProps) => (
                <YearTooltip {...props} series={series} />
              )}
            />
            {series.map((item) => (
              <Line
                key={item.key}
                type="linear"
                dataKey={item.key}
                name={item.name}
                stroke={item.color}
                strokeWidth={2}
                strokeLinejoin="round"
                strokeLinecap="round"
                dot={{ r: 4, fill: item.color, stroke: colors.surface, strokeWidth: 2 }}
                activeDot={{ r: 5, fill: item.color, stroke: colors.surface, strokeWidth: 2 }}
                isAnimationActive={false}
                label={showEndLabels
                  ? ({ x, y, index }: { x?: number | string; y?: number | string; index?: number }) => (
                    index === lastIndex ? (
                      <text x={Number(x) + 10} y={Number(y)} dy={4} fill={colors.labelText} fontSize={11} fontWeight={600}>
                        {item.name}
                      </text>
                    ) : <g />
                  )
                  : undefined}
              />
            ))}
          </LineChart>
        </ResponsiveContainer>
      </div>

      <table className="sr-only">
        <caption>{t('investments.analysis.external.chart.title')}</caption>
        <thead>
          <tr>
            <th scope="col">{t('investments.analysis.external.filters.year')}</th>
            {series.map((item) => <th key={item.key} scope="col">{item.name}</th>)}
          </tr>
        </thead>
        <tbody>
          {points.map((point) => (
            <tr key={point.year}>
              <th scope="row">{point.year}</th>
              {series.map((item) => <td key={item.key}>{formatCurrency(point[item.key])}</td>)}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

interface YearTooltipProps extends TooltipContentProps {
  series: { key: SeriesKey; name: string; color: string }[];
}

function YearTooltip({ active, label, payload, series }: YearTooltipProps) {
  if (!active || payload.length === 0) {
    return null;
  }

  const point = payload[0].payload as ExternalFlowYearlyPoint;
  return (
    <ChartTooltipCard
      title={String(label)}
      rows={series.map((item) => ({
        key: item.key,
        label: item.name,
        value: formatCurrency(point[item.key]),
        color: item.color,
      }))}
    />
  );
}

/** Estimates whether the two end labels would overlap, from the last values relative to the value range. */
function endLabelsCollide(points: ExternalFlowYearlyPoint[]): boolean {
  const values = points.flatMap((point) => [point.deposited, point.netFlow, 0]);
  const range = Math.max(...values) - Math.min(...values) || 1;
  const plotHeight = CHART_HEIGHT - CHART_MARGIN.top - CHART_MARGIN.bottom - X_AXIS_HEIGHT;
  const last = points[points.length - 1];
  return (Math.abs(last.deposited - last.netFlow) / range) * plotHeight < MIN_END_LABEL_GAP;
}
