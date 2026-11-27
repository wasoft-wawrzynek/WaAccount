import { useMemo, useState } from 'react';
import {
  IconCashBanknoteMinus,
  IconCashBanknotePlus,
  IconCreditCardPay,
  IconCreditCardRefund,
  IconSwitchHorizontal,
} from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import {
  getExternalFlowOperations,
  getExternalFlowSummary,
} from '../../../../api/investments/endpoints';
import {
  ExternalOperationType,
  type ExternalFlowOperationItem,
  type ExternalFlowYearlyPoint,
} from '../../../../api/investments/models';
import { AppSelect } from '../../../../components/ui/AppSelect';
import { ErrorBanner } from '../../../../components/ui/ErrorBanner';
import { Pagination } from '../../../../components/ui/Pagination';
import { Panel } from '../../../../components/ui/Panel';
import { useAsyncData } from '../../../../hooks/useAsyncData';
import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from '../../shared/currency';
import {
  formatCurrency,
  formatDate,
  formatSignedCurrency,
  getSignedAmountClass,
} from '../../shared/helpers';
import { StatCard } from '../../shared/StatCard';

const DEFAULT_TYPES: ExternalOperationType[] = [
  ExternalOperationType.Deposit,
  ExternalOperationType.Withdrawal,
  ExternalOperationType.LoanDisbursement,
  ExternalOperationType.LoanRepayment,
];

const PAGE_SIZE_OPTIONS = [20, 50, 100];
const CHART_DEPOSITED_COLOR = 'rgb(132 255 0)';
const CHART_NET_FLOW_COLOR = 'rgb(77 153 0)';

type ExternalFlowVisualType =
  | 'Deposit'
  | 'Withdrawal'
  | 'LoanDisbursement'
  | 'LoanRepayment'
  | 'Transfer';

export function ExternalFlowsTab() {
  const { t } = useTranslation();
  const [selectedTypes, setSelectedTypes] = useState<ExternalOperationType[]>(DEFAULT_TYPES);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [pageSize, setPageSize] = useState(20);
  const [currentPage, setCurrentPage] = useState(1);

  const { data: summary, error: summaryError, reload: reloadSummary } = useAsyncData(getExternalFlowSummary, []);
  const operations = useAsyncData(
    () => getExternalFlowOperations({
      types: selectedTypes,
      year: selectedYear,
      skip: (currentPage - 1) * pageSize,
      take: pageSize,
    }),
    [currentPage, pageSize, selectedTypes, selectedYear]
  );
  const operationItems = operations.data?.items ?? [];
  const totalCount = operations.data?.totalCount ?? 0;

  const operationTypeOptions = useMemo(
    () => [
      { value: ExternalOperationType.Deposit, visualType: 'Deposit' as const },
      { value: ExternalOperationType.Withdrawal, visualType: 'Withdrawal' as const },
      { value: ExternalOperationType.LoanDisbursement, visualType: 'LoanDisbursement' as const },
      { value: ExternalOperationType.LoanRepayment, visualType: 'LoanRepayment' as const },
    ],
    []
  );

  const availableYears = useMemo(
    () => (summary?.yearlyPoints ?? []).map((item) => item.year).sort((a, b) => b - a),
    [summary]
  );

  // Every filter change resets `currentPage` to 1 and the year can only be picked from `availableYears`,
  // so neither needs re-validating against the loaded data.
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  const pageStart = totalCount === 0 ? 0 : (currentPage - 1) * pageSize + 1;
  const pageEnd = Math.min(currentPage * pageSize, totalCount);

  const yearSelectOptions = useMemo(() => {
    const allOption = [{ value: 'all', label: t('investments.analysis.external.filters.allYears') }];
    return allOption.concat(availableYears.map((year) => ({ value: String(year), label: String(year) })));
  }, [availableYears, t]);

  // At least one type always stays selected.
  const handleTypeToggle = (type: ExternalOperationType) => {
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
      {summaryError ? (
        <ErrorBanner message={summaryError.message} onRetry={reloadSummary} />
      ) : !summary ? (
        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 animate-pulse">
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
          <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
        </div>
      ) : (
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

          <Panel
            title={t('investments.analysis.external.chart.title')}
            actions={(
              <div className="flex items-center gap-4 text-xs font-semibold">
                <span className="inline-flex items-center gap-2 text-dark-700 dark:text-gray-300">
                  <span className="w-2.5 h-2.5 rounded-full" style={{ backgroundColor: CHART_DEPOSITED_COLOR }} />
                  {t('investments.analysis.external.chart.depositedSeries')}
                </span>
                <span className="inline-flex items-center gap-2 text-dark-700 dark:text-gray-300">
                  <span className="w-2.5 h-2.5 rounded-full" style={{ backgroundColor: CHART_NET_FLOW_COLOR }} />
                  {t('investments.analysis.external.chart.netFlowSeries')}
                </span>
              </div>
            )}
          >
            <YearlyFlowsChart points={summary.yearlyPoints} emptyLabel={t('investments.analysis.external.chart.empty')} />
          </Panel>
        </>
      )}

      <Panel title={t('investments.analysis.external.list.title')}>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-xs font-bold uppercase tracking-[0.16em] text-dark-500 dark:text-dark-400 mb-2">
              {t('investments.analysis.external.filters.types')}
            </p>
            <div className="flex flex-wrap gap-2">
              {operationTypeOptions.map((option) => {
                const active = selectedTypes.includes(option.value);
                const optionLabel = t(`investments.types.${option.visualType}`);
                return (
                  <button
                    key={option.value}
                    type="button"
                    onClick={() => handleTypeToggle(option.value)}
                    aria-label={optionLabel}
                    title={optionLabel}
                    className={[
                      'px-3 py-1.5 rounded-xl text-sm font-semibold border transition-colors text-dark-600 dark:text-gray-300',
                      active
                        ? 'border-primary-600/50 dark:border-primary-500/50'
                        : 'border-dark-300/70 dark:border-dark-700 bg-white/60 dark:bg-dark-900/40 hover:border-primary-500/40 dark:hover:border-primary-500/40',
                    ].join(' ')}
                  >
                    <span className="inline-flex items-center gap-1.5 min-w-0" title={t(`investments.types.${option.visualType}`)}>
                      {renderExternalFlowTypeIcon(option.visualType, 'h-4 w-4 shrink-0')}
                      <span className="hidden sm:inline">{t(`investments.typesShort.${option.visualType}`)}</span>
                      <span className="sr-only sm:hidden">{t(`investments.types.${option.visualType}`)}</span>
                    </span>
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

        {operations.error ? (
          <ErrorBanner message={operations.error.message} onRetry={operations.reload} />
        ) : operations.loading ? (
          <div className="space-y-2 animate-pulse">
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
            <div className="h-12 rounded-xl bg-dark-100/70 dark:bg-dark-800/60" />
          </div>
        ) : operationItems.length === 0 ? (
          <p className="text-sm text-dark-500 dark:text-dark-400 italic">
            {t('investments.analysis.external.list.empty')}
          </p>
        ) : (
          <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">
            {operationItems.map((operation) => (
              <OperationRowItem key={operation.id} operation={operation} />
            ))}
          </div>
        )}

        <div className="flex items-center justify-between gap-3 pt-2">
          <p className="text-[11px] sm:text-xs font-semibold text-dark-500 dark:text-dark-400 whitespace-nowrap shrink-0">
            {t('investments.analysis.external.pagination.summary', {
              start: pageStart,
              end: pageEnd,
              total: totalCount,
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

            <Pagination currentPage={currentPage} totalPages={totalPages} onPageChange={setCurrentPage} />
          </div>
        </div>
      </Panel>
    </section>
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

        <path d={depositedPath} fill="none" stroke={CHART_DEPOSITED_COLOR} strokeWidth="2.5" strokeLinejoin="round" strokeLinecap="round" />
        <path d={netFlowPath} fill="none" stroke={CHART_NET_FLOW_COLOR} strokeWidth="2.5" strokeLinejoin="round" strokeLinecap="round" />

        {points.map((point, index) => (
          <g key={point.year}>
            <circle cx={toX(index)} cy={toY(point.deposited)} r="3.5" fill={CHART_DEPOSITED_COLOR} />
            <circle cx={toX(index)} cy={toY(point.netFlow)} r="3.5" fill={CHART_NET_FLOW_COLOR} />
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

function OperationRowItem({ operation }: { operation: ExternalFlowOperationItem }) {
  const { t } = useTranslation();
  const styles = getTypeStyles(operation);
  const amountClass = getSignedAmountClass(operation.amount);
  const amountView = resolveOperationAmountView(operation);
  const visualType = mapExternalOperationTypeToVisualType(operation.type);

  return (
    <article className="py-3.5">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0 space-y-1.5">
          <div className="flex items-center gap-2 flex-wrap">
            <span className="text-xs font-semibold text-dark-500 dark:text-dark-400">{formatDate(operation.date)}</span>
            <span className={`px-2 py-0.5 rounded-full text-[11px] font-bold tracking-wide ${styles.badgeClass}`}>
              <span
                className="inline-flex items-center gap-1.5 min-w-0"
                title={t(`investments.types.${visualType}`)}
              >
                {renderExternalFlowTypeIcon(visualType, 'h-4 w-4 shrink-0')}
                <span className="hidden sm:inline">{t(`investments.typesShort.${visualType}`)}</span>
                <span className="sr-only sm:hidden">{t(`investments.types.${visualType}`)}</span>
              </span>
            </span>
          </div>

          {renderBusinessDetails(operation)}
        </div>

        <p className="text-base font-black text-right whitespace-nowrap text-dark-700 dark:text-gray-300">
          {renderAmountView(amountView, amountClass)}
        </p>
      </div>
    </article>
  );
}

function renderBusinessDetails(
  operation: ExternalFlowOperationItem
) {
  const sourceName = operation.sourceAccount?.name ?? '—';
  const destinationName = operation.destinationAccount?.name ?? '—';

  if (operation.type === ExternalOperationType.Deposit) {
    return (
      <p className="text-sm text-dark-700 dark:text-gray-300">{destinationName}</p>
    );
  }

  if (operation.type === ExternalOperationType.Withdrawal) {
    return (
      <p className="text-sm text-dark-700 dark:text-gray-300">{sourceName}</p>
    );
  }

  return (
    <p className="text-sm text-dark-700 dark:text-gray-300">
      {sourceName}
      <span className="mx-2 text-dark-400 dark:text-dark-500"> → </span>
      {destinationName}
    </p>
  );
}

interface OperationAmountView {
  main: string;
  secondary: string | null;
  mainFirst: boolean;
}

function resolveOperationAmountView(operation: ExternalFlowOperationItem): OperationAmountView {
  if (operation.type === ExternalOperationType.Deposit) {
    if (operation.destinationAmount !== null && operation.destinationAccount) {
      const destinationCurrencyCode = normalizeCurrencyCode(operation.destinationAccount.currencyCode);
      if (destinationCurrencyCode !== MAIN_CURRENCY_CODE) {
        return {
          main: formatSignedCurrency(operation.amount, MAIN_CURRENCY_CODE),
          secondary: formatCurrency(operation.destinationAmount, destinationCurrencyCode),
          mainFirst: true,
        };
      }
    }

    return {
      main: formatSignedCurrency(operation.amount, MAIN_CURRENCY_CODE),
      secondary: null,
      mainFirst: true,
    };
  }

  if (operation.type === ExternalOperationType.Withdrawal) {
    if (operation.destinationAmount !== null && operation.sourceAccount) {
      const sourceCurrencyCode = normalizeCurrencyCode(operation.sourceAccount.currencyCode);
      if (sourceCurrencyCode !== MAIN_CURRENCY_CODE) {
        return {
          main: formatSignedCurrency(operation.amount, MAIN_CURRENCY_CODE),
          secondary: formatCurrency(operation.destinationAmount, sourceCurrencyCode),
          mainFirst: false,
        };
      }
    }

    return {
      main: formatSignedCurrency(operation.amount, MAIN_CURRENCY_CODE),
      secondary: null,
      mainFirst: true,
    };
  }

  const sourceCurrencyCode = normalizeCurrencyCode(operation.sourceAccount?.currencyCode);
  const destinationCurrencyCode = normalizeCurrencyCode(operation.destinationAccount?.currencyCode);

  if (operation.destinationAmount !== null) {
    return {
      main: formatSignedCurrency(operation.amount, sourceCurrencyCode),
      secondary: formatCurrency(operation.destinationAmount, destinationCurrencyCode),
      mainFirst: true,
    };
  }

  return {
    main: formatSignedCurrency(operation.amount, sourceCurrencyCode),
    secondary: null,
    mainFirst: true,
  };
}

function renderAmountView(view: OperationAmountView, mainClass: string) {
  if (!view.secondary) {
    return <span className={mainClass}>{view.main}</span>;
  }

  if (view.mainFirst) {
    return (
      <>
        <span className={mainClass}>{view.main}</span>
        <span className="mx-1.5 text-dark-400 dark:text-dark-500">→</span>
        <span className="font-semibold">{view.secondary}</span>
      </>
    );
  }

  return (
    <>
      <span className="font-semibold">{view.secondary}</span>
      <span className="mx-1.5 text-dark-400 dark:text-dark-500">→</span>
      <span className={mainClass}>{view.main}</span>
    </>
  );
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

function getTypeStyles(operation: ExternalFlowOperationItem): { badgeClass: string } {
  if (operation.amount > 0) {
    return {
      badgeClass: 'bg-primary-100 dark:bg-primary-900/40 text-primary-800 dark:text-primary-300',
    };
  }

  if (operation.amount < 0) {
    return {
      badgeClass: 'bg-red-100 dark:bg-red-950/45 text-red-800 dark:text-red-300',
    };
  }

  return {
    badgeClass: 'bg-dark-200/70 dark:bg-dark-800/80 text-dark-700 dark:text-gray-200',
  };
}

function mapExternalOperationTypeToVisualType(type: ExternalOperationType): ExternalFlowVisualType {
  switch (type) {
    case ExternalOperationType.Deposit:
      return 'Deposit';
    case ExternalOperationType.Withdrawal:
      return 'Withdrawal';
    case ExternalOperationType.LoanDisbursement:
      return 'LoanDisbursement';
    case ExternalOperationType.LoanRepayment:
      return 'LoanRepayment';
    default:
      return 'Transfer';
  }
}

function renderExternalFlowTypeIcon(type: ExternalFlowVisualType, className: string) {
  switch (type) {
    case 'Deposit':
      return <IconCashBanknotePlus className={className} aria-hidden="true" />;
    case 'Withdrawal':
      return <IconCashBanknoteMinus className={className} aria-hidden="true" />;
    case 'LoanDisbursement':
      return <IconCreditCardPay className={className} aria-hidden="true" />;
    case 'LoanRepayment':
      return <IconCreditCardRefund className={className} aria-hidden="true" />;
    case 'Transfer':
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
    default:
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
  }
}
