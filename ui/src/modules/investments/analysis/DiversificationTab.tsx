import { useCallback, useEffect, useMemo, useState } from 'react';
import type { TFunction } from 'i18next';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import { getInvestmentsDiversification } from '../../../api/investments/endpoints';
import {
  MarketInfluence,
  type DiversificationCategoryBreakdown,
  type DiversificationSummary,
} from '../../../api/investments/models';
import { MAIN_CURRENCY_CODE } from '../currency';
import { getAccountLiquidityName } from '../enumLabels';
import { formatApproximatePln, formatCurrency } from '../helpers';

const LIQUIDITY_COLORS = ['#79B84D', '#2FA58A', '#4D9BC7'];
const CURRENCY_COLORS = ['#79B84D', '#50B97D', '#2FA58A', '#3F9DB8', '#4D9BC7', '#6488D2', '#B89952'];
const MARKET_IMPACT_COLORS = ['#79B84D', '#3F9DB8'];

interface Props {
  refreshToken: number;
}

interface ChartSlice {
  id: string;
  color: string;
  valuePln: number;
  share: number;
}

export function DiversificationTab({ refreshToken }: Props) {
  const { t, i18n } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [summary, setSummary] = useState<DiversificationSummary | null>(null);

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getInvestmentsDiversification();
      setSummary(data);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => {
    loadData();
  }, [loadData, refreshToken]);

  const shareFormatter = useMemo(
    () => new Intl.NumberFormat(i18n.language || undefined, {
      style: 'percent',
      minimumFractionDigits: 1,
      maximumFractionDigits: 1,
    }),
    [i18n.language]
  );

  const formatShare = useCallback((value: number) => shareFormatter.format(value), [shareFormatter]);

  const sections = useMemo(() => {
    if (!summary) {
      return [] as DimensionSection[];
    }

    const availabilityCategories = summary.availabilityCategories.map((item) => ({
      id: `availability-${item.liquidity}`,
      label: t(`investments.accountLiquidity.${getAccountLiquidityName(item.liquidity)}`),
      breakdown: item.breakdown,
    }));

    const currencyCategories = summary.currencyCategories.map((item) => ({
      id: `currency-${item.currencyCode}`,
      label: item.currencyCode,
      breakdown: item.breakdown,
    }));

    const marketInfluenceCategories = summary.marketInfluenceCategories.map((item) => ({
      id: `market-influence-${item.marketInfluence}`,
      label: item.marketInfluence === MarketInfluence.MarketIndexed
        ? t('investments.analysis.diversification.marketImpact.marketIndexed')
        : t('investments.analysis.diversification.marketImpact.interestBased'),
      breakdown: item.breakdown,
    }));

    return [
      {
        id: 'availability',
        title: t('investments.analysis.diversification.dimensions.liquidity'),
        categories: availabilityCategories,
        colors: LIQUIDITY_COLORS,
      },
      {
        id: 'currency',
        title: t('investments.analysis.diversification.dimensions.currency'),
        categories: currencyCategories,
        colors: CURRENCY_COLORS,
      },
      {
        id: 'market-impact',
        title: t('investments.analysis.diversification.dimensions.marketImpact'),
        categories: marketInfluenceCategories,
        colors: MARKET_IMPACT_COLORS,
      },
    ] as DimensionSection[];
  }, [summary, t]);

  if (loading) {
    return (
      <section className="space-y-4">
        <div className="rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/35 p-4 sm:p-5 animate-pulse">
          <div className="h-5 w-56 rounded bg-dark-200/70 dark:bg-dark-700/70" />
          <div className="mt-3 h-4 w-11/12 rounded bg-dark-200/60 dark:bg-dark-700/60" />
          <div className="mt-4 flex gap-2">
            <div className="h-7 w-48 rounded-full bg-dark-200/70 dark:bg-dark-700/70" />
            <div className="h-7 w-44 rounded-full bg-dark-200/70 dark:bg-dark-700/70" />
          </div>
        </div>

        <div className="grid grid-cols-1 xl:grid-cols-2 gap-4 animate-pulse">
          <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
          <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
          <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
        </div>
      </section>
    );
  }

  if (error) {
    return (
      <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
        <p className="text-sm text-red-700 dark:text-red-300">{error}</p>
        <button
          type="button"
          onClick={loadData}
          className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
        >
          {t('common.retry')}
        </button>
      </section>
    );
  }

  if (!summary || summary.accountCount === 0) {
    return (
      <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5">
        <p className="text-sm text-dark-600 dark:text-dark-300">
          {t('investments.analysis.diversification.noAccounts')}
        </p>
      </section>
    );
  }

  return (
    <section className="space-y-6">
      <div className="flex items-center justify-end">
        <p className="text-xs sm:text-sm font-semibold text-dark-600 dark:text-dark-300">
          {t('investments.analysis.diversification.summary.valuedBase', { value: formatCurrency(summary.totalValuedPln) })}
        </p>
      </div>

      {summary.valuedAccountCount === 0 ? (
        <section className="rounded-2xl border border-amber-400/40 dark:border-amber-500/40 bg-amber-50/60 dark:bg-amber-950/20 p-4 sm:p-5">
          <p className="text-sm font-semibold text-amber-700 dark:text-amber-300">
            {t('investments.analysis.diversification.noValuedAccounts')}
          </p>
        </section>
      ) : null}

      {summary.unvaluedAccounts.length > 0 ? (
        <section className="rounded-2xl border border-amber-400/40 dark:border-amber-500/40 bg-amber-50/60 dark:bg-amber-950/20 p-4 sm:p-5 space-y-3">
          <div>
            <h4 className="text-sm sm:text-base font-bold text-amber-900 dark:text-amber-200">
              {t('investments.analysis.diversification.unvalued.title')}
            </h4>
            <p className="text-xs text-amber-800 dark:text-amber-300 mt-1">
              {t('investments.analysis.diversification.unvalued.hint')}
            </p>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-x-5 gap-y-2.5">
            {summary.unvaluedAccounts.map((account) => (
              <div key={account.id} className="grid grid-cols-[minmax(0,1fr)_auto] gap-3 items-start">
                <div className="min-w-0">
                  <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{account.name}</p>
                  <p className="text-[11px] text-dark-600 dark:text-dark-300">{account.currencyCode}</p>
                </div>
                <p className="text-xs font-semibold text-dark-800 dark:text-dark-100 whitespace-nowrap">
                  {formatCurrency(account.balance, account.currencyCode)}
                </p>
              </div>
            ))}
          </div>
        </section>
      ) : null}

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
        {sections.map((section) => (
          <DimensionCard
            key={section.id}
            section={section}
            formatShare={formatShare}
            t={t}
          />
        ))}
      </div>
    </section>
  );
}

interface DimensionCardProps {
  section: DimensionSection;
  formatShare: (value: number) => string;
  t: TFunction;
}

function DimensionCard({
  section,
  formatShare,
  t,
}: DimensionCardProps) {
  const chartSlices = section.categories.map((category, index) => ({
    id: category.id,
    color: section.colors[index % section.colors.length],
    valuePln: category.breakdown.valuePln,
    share: category.breakdown.share,
  }));

  const totalValue = section.categories.reduce((sum, category) => sum + category.breakdown.valuePln, 0);

  return (
    <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <h4 className="text-base sm:text-lg font-bold text-dark-900 dark:text-white">{section.title}</h4>
        <p className="text-xs font-semibold text-dark-600 dark:text-dark-300">
          {formatCurrency(totalValue)}
        </p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-[220px_minmax(0,1fr)] gap-8 lg:gap-10 items-start">
        <DonutChart
          title={section.title}
          slices={chartSlices}
          t={t}
        />

        <div className="min-w-0 space-y-4">
          {section.categories.map((category, index) => (
            <CategoryCard
              key={category.id}
              category={category}
              color={section.colors[index % section.colors.length]}
              formatShare={formatShare}
              t={t}
            />
          ))}
        </div>
      </div>
    </section>
  );
}

interface CategoryCardProps {
  category: DimensionCategory;
  color: string;
  formatShare: (value: number) => string;
  t: TFunction;
}

function CategoryCard({ category, color, formatShare, t }: CategoryCardProps) {
  return (
    <article className="space-y-2 pb-3 border-b border-dark-200/70 dark:border-dark-700/70 last:border-b-0 last:pb-0">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <div className="flex items-center gap-2 min-w-0">
            <span className="w-2.5 h-2.5 rounded-full shrink-0" style={{ backgroundColor: color }} aria-hidden="true" />
            <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{category.label}</p>
          </div>
          <p className="text-xs text-dark-500 dark:text-dark-400 mt-0.5">
            {formatCurrency(category.breakdown.valuePln)}
          </p>
        </div>

        <p className="text-sm font-bold text-dark-900 dark:text-dark-100 whitespace-nowrap">
          {formatShare(category.breakdown.share)}
        </p>
      </div>

      {category.breakdown.accounts.length === 0 ? (
        <p className="text-xs text-dark-500 dark:text-dark-400 italic">
          {t('investments.analysis.diversification.category.empty')}
        </p>
      ) : (
        <div className="space-y-1.5">
          {category.breakdown.accounts.map((account) => {
            const approximateValue = account.currencyCode === MAIN_CURRENCY_CODE
              ? null
              : formatApproximatePln(account.approximateBalancePln);

            return (
              <div
                key={account.id}
                className="grid grid-cols-[minmax(0,1fr)_auto] gap-3 items-start"
              >
                <div className="min-w-0">
                  <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{account.name}</p>
                  <p className="text-[11px] text-dark-500 dark:text-dark-400 truncate">
                    {account.currencyCode}
                  </p>
                </div>

                <div className="text-right">
                  <p className="text-xs font-semibold text-dark-800 dark:text-dark-100 whitespace-nowrap">
                    {formatCurrency(account.balance, account.currencyCode)}
                  </p>
                  {approximateValue ? (
                    <p className="text-[11px] whitespace-nowrap text-dark-500 dark:text-dark-400">
                      {approximateValue}
                    </p>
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

interface DonutChartProps {
  title: string;
  slices: ChartSlice[];
  t: TFunction;
}

function DonutChart({ title, slices, t }: DonutChartProps) {
  const positiveSlices = slices.filter((slice) => slice.valuePln > 0);
  const gradient = positiveSlices.length > 0
    ? buildConicGradient(positiveSlices)
    : 'conic-gradient(#cbd5e1 0deg 360deg)';

  return (
    <div className="mx-auto w-full max-w-[15rem]">
      <div
        role="img"
        aria-label={t('investments.analysis.diversification.chart.ariaLabel', { title })}
        className="relative h-52 w-52 mx-auto"
      >
        <div
          className="h-full w-full rounded-full border border-dark-200/70 dark:border-dark-700/70 shadow-inner"
          style={{ background: gradient }}
        />
        <div className="absolute inset-[24%] rounded-full bg-light-50 dark:bg-dark-900 border border-dark-200/70 dark:border-dark-700/70" />
      </div>

      {positiveSlices.length === 0 ? (
        <p className="mt-2 text-center text-xs text-dark-500 dark:text-dark-400 italic">
          {t('investments.analysis.diversification.chart.empty')}
        </p>
      ) : null}
    </div>
  );
}

function buildConicGradient(slices: ChartSlice[]): string {
  let offset = 0;
  const separatorDegrees = slices.length > 1 ? 1.2 : 0;
  const segments: string[] = [];

  slices.forEach((slice, index) => {
    const start = offset * 360;
    const isLast = index === slices.length - 1;
    const nextOffset = offset + slice.share;
    const rawEnd = isLast ? 360 : nextOffset * 360;
    const end = Math.max(start, rawEnd - separatorDegrees);

    segments.push(`${slice.color} ${start}deg ${end}deg`);
    if (!isLast && separatorDegrees > 0) {
      segments.push(`rgba(12, 18, 16, 0.92) ${end}deg ${rawEnd}deg`);
    }

    offset = nextOffset;
  });

  return `conic-gradient(${segments.join(', ')})`;
}

interface DimensionCategory {
  id: string;
  label: string;
  breakdown: DiversificationCategoryBreakdown;
}

interface DimensionSection {
  id: 'availability' | 'currency' | 'market-impact';
  title: string;
  categories: DimensionCategory[];
  colors: string[];
}
