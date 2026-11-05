import { useCallback, useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  getExternalFlowOperations,
  getExternalFlowSummary,
} from '../../../api/investments/endpoints';
import {
  InvestmentOperationType,
  type ExternalFlowOperationItem,
  type ExternalFlowSummary,
  type ExternalFlowYearlyPoint,
  type InvestmentsPagedResult,
} from '../../../api/investments/models';
import { AppSelect } from '../../../components/ui/AppSelect';
import { MAIN_CURRENCY_CODE, isMainCurrencyCode, normalizeCurrencyCode } from '../currency';
import { getOperationTypeName } from '../enumLabels';
import { formatCurrency, formatDate } from '../helpers';

const DEFAULT_TYPES: InvestmentOperationType[] = [
  InvestmentOperationType.Deposit,
  InvestmentOperationType.LoanDisbursement,
  InvestmentOperationType.LoanRepayment,
];

const PAGE_SIZE_OPTIONS = [20, 50, 100];

interface Props {
  refreshToken: number;
}

export function ExternalFlowsTab({ refreshToken }: Props) {
  const { t } = useTranslation();
  const [summaryLoading, setSummaryLoading] = useState(true);
  const [summaryError, setSummaryError] = useState('');
  const [summary, setSummary] = useState<ExternalFlowSummary | null>(null);

  const [operationsLoading, setOperationsLoading] = useState(true);
  const [operationsError, setOperationsError] = useState('');
  const [operationsPage, setOperationsPage] = useState<InvestmentsPagedResult<ExternalFlowOperationItem>>({
    items: [],
    totalCount: 0,
    hasMore: false,
  });

  const [selectedTypes, setSelectedTypes] = useState<InvestmentOperationType[]>(DEFAULT_TYPES);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [pageSize, setPageSize] = useState(20);
  const [currentPage, setCurrentPage] = useState(1);

  const operationTypeOptions = useMemo(
    () => [
      { value: InvestmentOperationType.Deposit, label: t('investments.types.Deposit') },
      { value: InvestmentOperationType.LoanDisbursement, label: t('investments.types.LoanDisbursement') },
      { value: InvestmentOperationType.LoanRepayment, label: t('investments.types.LoanRepayment') },
    ],
    [t]
  );

  const availableYears = useMemo(
    () => (summary?.yearlyPoints ?? []).map((item) => item.year).sort((a, b) => b - a),
    [summary]
  );

  useEffect(() => {
    if (selectedYear !== null && !availableYears.includes(selectedYear)) {
      setSelectedYear(null);
      setCurrentPage(1);
    }
  }, [availableYears, selectedYear]);

  const loadSummary = useCallback(async () => {
    try {
      setSummaryLoading(true);
      setSummaryError('');
      const data = await getExternalFlowSummary();
      setSummary(data);
    } catch (err) {
      setSummaryError((err as ApiError).message || t('common.error'));
    } finally {
      setSummaryLoading(false);
    }
  }, [t]);

  const loadOperations = useCallback(async () => {
    if (selectedTypes.length === 0) {
      setOperationsPage({ items: [], totalCount: 0, hasMore: false });
      setOperationsLoading(false);
      setOperationsError('');
      return;
    }

    try {
      setOperationsLoading(true);
      setOperationsError('');
      const result = await getExternalFlowOperations({
        types: selectedTypes,
        year: selectedYear,
        skip: (currentPage - 1) * pageSize,
        take: pageSize,
      });
      setOperationsPage(result);
    } catch (err) {
      setOperationsError((err as ApiError).message || t('common.error'));
    } finally {
      setOperationsLoading(false);
    }
  }, [currentPage, pageSize, selectedTypes, selectedYear, t]);

  useEffect(() => {
    loadSummary();
  }, [loadSummary, refreshToken]);

  useEffect(() => {
    loadOperations();
  }, [loadOperations, refreshToken]);

  const totalPages = useMemo(() => {
    const pages = Math.ceil(operationsPage.totalCount / pageSize);
    return Math.max(1, pages || 1);
  }, [operationsPage.totalCount, pageSize]);

  useEffect(() => {
    if (currentPage > totalPages) {
      setCurrentPage(totalPages);
    }
  }, [currentPage, totalPages]);

  const pageStart = operationsPage.totalCount === 0 ? 0 : (currentPage - 1) * pageSize + 1;
  const pageEnd = Math.min(currentPage * pageSize, operationsPage.totalCount);

  const yearSelectOptions = useMemo(() => {
    const allOption = [{ value: 'all', label: t('investments.analysis.external.filters.allYears') }];
    return allOption.concat(availableYears.map((year) => ({ value: String(year), label: String(year) })));
  }, [availableYears, t]);

  const paginationPages = useMemo(() => buildVisiblePages(currentPage, totalPages), [currentPage, totalPages]);

  const handleTypeToggle = (type: InvestmentOperationType) => {
    setSelectedTypes((prev) => {
      if (prev.includes(type)) {
        if (prev.length === 1) {
          return prev;
        }

        return prev.filter((item) => item !== type);
      }

      return [...prev, type];
    });

    setCurrentPage(1);
  };

  return (
    <section className="space-y-6">
      {summaryLoading ? (
        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 animate-pulse">
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
        </div>
      ) : summaryError ? (
        <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
          <p className="text-sm text-red-700 dark:text-red-300">{summaryError}</p>
          <button
            type="button"
            onClick={loadSummary}
            className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
          >
            {t('common.retry')}
          </button>
        </section>
      ) : summary ? (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            <StatCard
              title={t('investments.analysis.external.cards.totalDeposited')}
              value={formatCurrency(summary.totalDeposited)}
              hint={t('investments.analysis.external.cards.totalDepositedHint')}
            />
            <StatCard
              title={t('investments.analysis.external.cards.totalInLoans')}
              value={formatCurrency(summary.totalInLoans)}
              hint={t('investments.analysis.external.cards.totalInLoansHint')}
            />
            <StatCard
              title={t('investments.analysis.external.cards.avgYearlyDeposited')}
              value={formatCurrency(summary.averageYearlyDeposited)}
              hint={t('investments.analysis.external.cards.avgYearsHint', { count: summary.yearsInAverage })}
            />
            <StatCard
              title={t('investments.analysis.external.cards.avgYearlyNetFlow')}
              value={formatCurrency(summary.averageYearlyNetFlow)}
              hint={t('investments.analysis.external.cards.avgYearsHint', { count: summary.yearsInAverage })}
            />
          </div>

          <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
            <div className="flex items-center justify-between gap-3 flex-wrap">
              <h4 className="text-base sm:text-lg font-bold text-dark-900 dark:text-white">
                {t('investments.analysis.external.chart.title')}
              </h4>
              <div className="flex items-center gap-4 text-xs font-semibold">
                <span className="inline-flex items-center gap-2 text-dark-700 dark:text-gray-300">
                  <span className="w-2.5 h-2.5 rounded-full bg-emerald-500" />
                  {t('investments.analysis.external.chart.depositedSeries')}
                </span>
                <span className="inline-flex items-center gap-2 text-dark-700 dark:text-gray-300">
                  <span className="w-2.5 h-2.5 rounded-full bg-primary-500" />
                  {t('investments.analysis.external.chart.netFlowSeries')}
                </span>
              </div>
            </div>
            <YearlyFlowsChart points={summary.yearlyPoints} emptyLabel={t('investments.analysis.external.chart.empty')} />
          </section>
        </>
      ) : null}

      <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
        <div className="flex flex-col gap-3">
          <h4 className="text-base sm:text-lg font-bold text-dark-900 dark:text-white">
            {t('investments.analysis.external.list.title')}
          </h4>

          <div className="flex flex-wrap items-start justify-between gap-3">
            <div className="min-w-0">
              <p className="text-xs font-bold uppercase tracking-[0.16em] text-dark-500 dark:text-dark-400 mb-2">
                {t('investments.analysis.external.filters.types')}
              </p>
              <div className="flex flex-wrap gap-2">
                {operationTypeOptions.map((option) => {
                  const active = selectedTypes.includes(option.value);
                  return (
                    <button
                      key={option.value}
                      type="button"
                      onClick={() => handleTypeToggle(option.value)}
                      className={[
                        'px-3 py-1.5 rounded-xl text-sm font-semibold border transition-colors',
                        active
                          ? 'border-primary-600/50 dark:border-primary-500/50 bg-primary-500/15 dark:bg-primary-500/20 text-primary-700 dark:text-primary-300'
                          : 'border-dark-300/70 dark:border-dark-700 bg-white/60 dark:bg-dark-900/40 text-dark-600 dark:text-gray-300 hover:border-primary-500/40 dark:hover:border-primary-500/40',
                      ].join(' ')}
                    >
                      {option.label}
                    </button>
                  );
                })}
              </div>
            </div>

            <div className="sm:ml-auto">
              <label className="block text-xs font-bold uppercase tracking-[0.16em] text-dark-500 dark:text-dark-400 mb-2">
                {t('investments.analysis.external.filters.year')}
              </label>
              <AppSelect
                fullWidth={false}
                size="sm"
                className="min-w-[9.5rem]"
                value={selectedYear === null ? 'all' : String(selectedYear)}
                onChange={(value) => {
                  setSelectedYear(value === 'all' ? null : Number.parseInt(value, 10));
                  setCurrentPage(1);
                }}
                options={yearSelectOptions}
              />
            </div>
          </div>
        </div>

        {operationsError ? (
          <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
            <p className="text-sm text-red-700 dark:text-red-300">{operationsError}</p>
            <button
              type="button"
              onClick={loadOperations}
              className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
            >
              {t('common.retry')}
            </button>
          </section>
        ) : operationsLoading ? (
          <div className="space-y-2 animate-pulse">
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
          </div>
        ) : operationsPage.items.length === 0 ? (
          <p className="text-sm text-dark-500 dark:text-dark-400 italic">
            {t('investments.analysis.external.list.empty')}
          </p>
        ) : (
          <>
            <div className="md:hidden space-y-2">
              {operationsPage.items.map((operation) => (
                <OperationCard key={operation.id} operation={operation} />
              ))}
            </div>

            <div className="hidden md:block overflow-x-auto rounded-2xl border border-primary-600/15 dark:border-primary-500/10">
              <table className="w-full text-sm">
                <thead>
                  <tr className="bg-white/40 dark:bg-dark-800/60 text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">
                    <th className="px-4 py-3 text-left">{t('investments.analysis.table.date')}</th>
                    <th className="px-4 py-3 text-left">{t('investments.analysis.table.type')}</th>
                    <th className="px-4 py-3 text-left">{t('investments.analysis.table.sourceAccount')}</th>
                    <th className="px-4 py-3 text-left">{t('investments.analysis.table.destinationAccount')}</th>
                    <th className="px-4 py-3 text-right">{t('investments.analysis.table.amount')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-primary-600/8 dark:divide-primary-500/8">
                  {operationsPage.items.map((operation) => (
                    <OperationRow key={operation.id} operation={operation} />
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}

        <div className="flex items-center justify-between gap-3 pt-2">
          <p className="text-[11px] sm:text-xs font-semibold text-dark-500 dark:text-dark-400 whitespace-nowrap shrink-0">
            {t('investments.analysis.external.pagination.summary', {
              start: pageStart,
              end: pageEnd,
              total: operationsPage.totalCount,
            })}
          </p>

          <div className="ml-auto min-w-0 flex items-center gap-2 sm:gap-3">
            <div className="hidden sm:flex items-center gap-2">
              <span className="text-xs font-semibold text-dark-500 dark:text-dark-400 whitespace-nowrap">
                {t('investments.analysis.external.filters.pageSizeInline')}
              </span>
              <AppSelect
                fullWidth={false}
                size="sm"
                className="min-w-[4.75rem]"
                value={String(pageSize)}
                onChange={(value) => {
                  setPageSize(Number.parseInt(value, 10));
                  setCurrentPage(1);
                }}
                options={PAGE_SIZE_OPTIONS.map((size) => ({ value: String(size), label: String(size) }))}
              />
            </div>

            <div className="flex items-center gap-1.5 min-w-0 overflow-x-auto">
              <button
                type="button"
                onClick={() => setCurrentPage((value) => Math.max(1, value - 1))}
                disabled={currentPage <= 1}
                aria-label={t('investments.analysis.external.pagination.previous')}
                title={t('investments.analysis.external.pagination.previous')}
                className="h-9 w-9 inline-flex items-center justify-center rounded-lg border border-dark-300/80 dark:border-dark-700 bg-white/70 dark:bg-dark-900/35 text-dark-700 dark:text-gray-300 disabled:opacity-50 disabled:cursor-not-allowed"
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" aria-hidden="true">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M15 19l-7-7 7-7" />
                </svg>
              </button>

              {paginationPages.map((page, index) => (
                page < 0 ? (
                  <span key={`gap-${index}`} className="px-2 text-dark-400 dark:text-dark-500">…</span>
                ) : (
                  <button
                    key={page}
                    type="button"
                    onClick={() => setCurrentPage(page)}
                    className={[
                      'h-9 min-w-9 px-2 rounded-lg border text-sm font-semibold transition-colors',
                      page === currentPage
                        ? 'border-primary-600/60 dark:border-primary-500/60 bg-primary-500/15 dark:bg-primary-500/20 text-primary-700 dark:text-primary-300'
                        : 'border-dark-300/80 dark:border-dark-700 bg-white/70 dark:bg-dark-900/35 text-dark-700 dark:text-gray-300 hover:border-primary-500/40',
                    ].join(' ')}
                  >
                    {page}
                  </button>
                )
              ))}

              <button
                type="button"
                onClick={() => setCurrentPage((value) => Math.min(totalPages, value + 1))}
                disabled={currentPage >= totalPages}
                aria-label={t('investments.analysis.external.pagination.next')}
                title={t('investments.analysis.external.pagination.next')}
                className="h-9 w-9 inline-flex items-center justify-center rounded-lg border border-dark-300/80 dark:border-dark-700 bg-white/70 dark:bg-dark-900/35 text-dark-700 dark:text-gray-300 disabled:opacity-50 disabled:cursor-not-allowed"
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" aria-hidden="true">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M9 5l7 7-7 7" />
                </svg>
              </button>
            </div>
          </div>
        </div>
      </section>
    </section>
  );
}

function StatCard({ title, value, hint }: { title: string; value: string; hint: string }) {
  return (
    <div className="rounded-xl border border-dark-200/70 dark:border-dark-700/80 bg-dark-100/20 dark:bg-dark-900/35 p-4">
      <p className="text-xs uppercase tracking-wide font-bold text-dark-500 dark:text-dark-400">{title}</p>
      <p className="mt-2 text-xl font-black text-dark-900 dark:text-primary-300">{value}</p>
      <p className="mt-1 text-xs text-dark-500 dark:text-dark-400">{hint}</p>
    </div>
  );
}

function YearlyFlowsChart({ points, emptyLabel }: { points: ExternalFlowYearlyPoint[]; emptyLabel: string }) {
  if (points.length === 0) {
    return <p className="text-sm text-dark-500 dark:text-dark-400 italic">{emptyLabel}</p>;
  }

  const chartWidth = Math.max(360, points.length * 84);
  const chartHeight = 230;

  const allValues = points.flatMap((point) => [point.deposited, point.netFlow, 0]);
  const minValue = Math.min(...allValues);
  const maxValue = Math.max(...allValues);
  const tickValues = buildChartTickValues(minValue, maxValue);
  const maxTickLabelLength = Math.max(...tickValues.map((value) => formatCurrency(value).length));
  const padding = {
    top: 16,
    right: 18,
    bottom: 38,
    left: Math.max(52, maxTickLabelLength * 7 + 12),
  };
  const plotWidth = Math.max(1, chartWidth - padding.left - padding.right);
  const plotHeight = Math.max(1, chartHeight - padding.top - padding.bottom);
  const range = maxValue - minValue || 1;

  const xStep = points.length > 1 ? plotWidth / (points.length - 1) : 0;
  const toX = (index: number) => padding.left + (points.length > 1 ? xStep * index : plotWidth / 2);
  const toY = (value: number) => padding.top + ((maxValue - value) / range) * plotHeight;

  const buildPath = (selector: (point: ExternalFlowYearlyPoint) => number) =>
    points
      .map((point, index) => `${index === 0 ? 'M' : 'L'} ${toX(index)} ${toY(selector(point))}`)
      .join(' ');

  const depositedPath = buildPath((point) => point.deposited);
  const netFlowPath = buildPath((point) => point.netFlow);

  return (
    <div className="overflow-x-auto">
      <svg width={chartWidth} height={chartHeight} role="img" aria-label="yearly external flows chart" className="min-w-full">
        {tickValues.map((value) => {
          const y = toY(value);
          return (
            <g key={value}>
              <line
                x1={padding.left}
                y1={y}
                x2={chartWidth - padding.right}
                y2={y}
                className={value === 0 ? 'stroke-dark-300/80 dark:stroke-dark-600/80' : 'stroke-dark-200/70 dark:stroke-dark-700/80'}
                strokeWidth={value === 0 ? 1.5 : 1}
              />
              <text
                x={padding.left - 8}
                y={y + 4}
                textAnchor="end"
                className="fill-dark-500 dark:fill-dark-400"
                fontSize="11"
                fontWeight="600"
              >
                {formatCurrency(value)}
              </text>
            </g>
          );
        })}

        <path d={depositedPath} fill="none" stroke="rgb(16 185 129)" strokeWidth="2.5" strokeLinejoin="round" strokeLinecap="round" />
        <path d={netFlowPath} fill="none" stroke="rgb(58 130 246)" strokeWidth="2.5" strokeLinejoin="round" strokeLinecap="round" />

        {points.map((point, index) => (
          <g key={point.year}>
            <circle cx={toX(index)} cy={toY(point.deposited)} r="3.5" fill="rgb(16 185 129)" />
            <circle cx={toX(index)} cy={toY(point.netFlow)} r="3.5" fill="rgb(58 130 246)" />
            <text
              x={toX(index)}
              y={chartHeight - 12}
              textAnchor="middle"
              className="fill-dark-500 dark:fill-dark-400"
              fontSize="11"
              fontWeight="700"
            >
              {point.year}
            </text>
          </g>
        ))}
      </svg>
    </div>
  );
}

function OperationCard({ operation }: { operation: ExternalFlowOperationItem }) {
  const { t } = useTranslation();
  const styles = getTypeStyles(operation.type);

  return (
    <article className={`rounded-xl border-l-4 border border-dark-200/70 dark:border-dark-700/80 ${styles.rowClass} p-3.5 space-y-2`}>
      <div className="flex items-center justify-between gap-3">
        <span className={`px-2 py-0.5 rounded-full text-[11px] font-bold uppercase tracking-wide ${styles.badgeClass}`}>
          {t(`investments.types.${getOperationTypeName(operation.type)}`)}
        </span>
        <span className="text-xs font-semibold text-dark-500 dark:text-dark-400">{formatDate(operation.date)}</span>
      </div>

      <div className="grid grid-cols-2 gap-2 text-xs">
        <div>
          <p className="uppercase tracking-wide font-semibold text-dark-500 dark:text-dark-400">{t('investments.analysis.table.sourceAccount')}</p>
          <p className="text-sm font-semibold text-dark-800 dark:text-gray-200 truncate">{operation.sourceAccount?.name ?? t('investments.analysis.external.list.externalSource')}</p>
        </div>
        <div>
          <p className="uppercase tracking-wide font-semibold text-dark-500 dark:text-dark-400">{t('investments.analysis.table.destinationAccount')}</p>
          <p className="text-sm font-semibold text-dark-800 dark:text-gray-200 truncate">{operation.destinationAccount?.name ?? '—'}</p>
        </div>
      </div>

      <p className="text-lg font-black text-dark-900 dark:text-primary-300">
        {formatOperationAmount(operation)}
      </p>
    </article>
  );
}

function OperationRow({ operation }: { operation: ExternalFlowOperationItem }) {
  const { t } = useTranslation();
  const styles = getTypeStyles(operation.type);

  return (
    <tr className={styles.rowClass}>
      <td className="px-4 py-2.5 text-dark-800 dark:text-gray-200 whitespace-nowrap">{formatDate(operation.date)}</td>
      <td className="px-4 py-2.5">
        <span className={`px-2 py-0.5 rounded-full text-[11px] font-bold uppercase tracking-wide ${styles.badgeClass}`}>
          {t(`investments.types.${getOperationTypeName(operation.type)}`)}
        </span>
      </td>
      <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{operation.sourceAccount?.name ?? t('investments.analysis.external.list.externalSource')}</td>
      <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{operation.destinationAccount?.name ?? '—'}</td>
      <td className="px-4 py-2.5 text-right font-bold text-dark-900 dark:text-primary-300 whitespace-nowrap">{formatOperationAmount(operation)}</td>
    </tr>
  );
}

function formatOperationAmount(operation: ExternalFlowOperationItem): string {
  const isForeignCurrencyDeposit =
    operation.type === InvestmentOperationType.Deposit &&
    !isMainCurrencyCode(operation.destinationAccount?.currencyCode);

  const currencyCode = isForeignCurrencyDeposit
    ? MAIN_CURRENCY_CODE
    : normalizeCurrencyCode(operation.destinationAccount?.currencyCode ?? operation.sourceAccount?.currencyCode);
  const signedAmount = operation.type === InvestmentOperationType.LoanDisbursement
    ? -Math.abs(operation.amount)
    : Math.abs(operation.amount);

  return `${signedAmount > 0 ? '+' : ''}${formatCurrency(signedAmount, currencyCode)}`;
}

function buildChartTickValues(minValue: number, maxValue: number): number[] {
  if (Number.isNaN(minValue) || Number.isNaN(maxValue)) {
    return [0];
  }

  if (maxValue === minValue) {
    return [Number(maxValue.toFixed(2))];
  }

  const midpoint = Number(((maxValue + minValue) / 2).toFixed(2));
  return Array.from(new Set([maxValue, midpoint, 0, minValue].map((value) => Number(value.toFixed(2))))).sort((a, b) => b - a);
}

function getTypeStyles(type: InvestmentOperationType): { rowClass: string; badgeClass: string } {
  switch (type) {
    case InvestmentOperationType.Deposit:
      return {
        rowClass: 'bg-emerald-50/70 dark:bg-emerald-950/45 border-emerald-300/65 dark:border-emerald-700/75',
        badgeClass: 'bg-emerald-100 dark:bg-emerald-900/40 text-emerald-800 dark:text-emerald-300',
      };
    case InvestmentOperationType.LoanDisbursement:
      return {
        rowClass: 'bg-red-50/70 dark:bg-red-950/45 border-red-300/65 dark:border-red-700/75',
        badgeClass: 'bg-red-100 dark:bg-red-950/45 text-red-800 dark:text-red-300',
      };
    case InvestmentOperationType.LoanRepayment:
      return {
        rowClass: 'bg-sky-50/70 dark:bg-sky-950/45 border-sky-300/65 dark:border-sky-700/75',
        badgeClass: 'bg-sky-100 dark:bg-sky-900/45 text-sky-800 dark:text-sky-300',
      };
    default:
      return {
        rowClass: 'bg-white/30 dark:bg-dark-900/20 border-dark-300/50 dark:border-dark-700/50',
        badgeClass: 'bg-dark-200/70 dark:bg-dark-800/80 text-dark-700 dark:text-gray-200',
      };
  }
}

function buildVisiblePages(currentPage: number, totalPages: number): number[] {
  if (totalPages <= 7) {
    return Array.from({ length: totalPages }, (_, index) => index + 1);
  }

  const pages: number[] = [];
  const start = Math.max(1, currentPage - 2);
  const end = Math.min(totalPages, currentPage + 2);

  if (start > 1) {
    pages.push(1);
    if (start > 2) {
      pages.push(-1);
    }
  }

  for (let page = start; page <= end; page += 1) {
    pages.push(page);
  }

  if (end < totalPages) {
    if (end < totalPages - 1) {
      pages.push(-2);
    }
    pages.push(totalPages);
  }

  return pages;
}
