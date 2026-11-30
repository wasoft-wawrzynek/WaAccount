import { useId, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getExternalFlowOperations } from '../../../../api/investments/endpoints';
import { ExternalOperationType } from '../../../../api/investments/models';
import { AppSelect } from '../../../../components/ui/AppSelect';
import { ErrorBanner } from '../../../../components/ui/ErrorBanner';
import { Pagination } from '../../../../components/ui/Pagination';
import { Panel } from '../../../../components/ui/Panel';
import { useAsyncData } from '../../../../hooks/useAsyncData';
import { OperationKindLabel } from '../../operations/OperationKindLabel';
import { OperationRow } from '../../operations/OperationRow';
import { EXTERNAL_OPERATION_KINDS } from '../../operations/operationKinds';

const FILTER_TYPES: ExternalOperationType[] = [
  ExternalOperationType.Deposit,
  ExternalOperationType.Withdrawal,
  ExternalOperationType.LoanDisbursement,
  ExternalOperationType.LoanRepayment,
];

const PAGE_SIZE_OPTIONS = [20, 50, 100];
const ALL_YEARS = 'all';
const filterLabelClass = 'block text-xs font-bold uppercase tracking-[0.16em] text-dark-500 dark:text-dark-400 mb-2';

interface Props {
  /** Years with flows, newest first; offered in the year filter. */
  availableYears: number[];
}

/** Paged list of money entering and leaving the investments, filtered by type and year. */
export function ExternalFlowsOperations({ availableYears }: Props) {
  const { t } = useTranslation();
  const yearSelectId = useId();
  const [selectedTypes, setSelectedTypes] = useState<ExternalOperationType[]>(FILTER_TYPES);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [pageSize, setPageSize] = useState(PAGE_SIZE_OPTIONS[0]);
  const [currentPage, setCurrentPage] = useState(1);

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

  // Every filter change resets `currentPage` to 1 and the year can only be picked from `availableYears`,
  // so neither needs re-validating against the loaded data.
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  const pageStart = totalCount === 0 ? 0 : (currentPage - 1) * pageSize + 1;
  const pageEnd = Math.min(currentPage * pageSize, totalCount);

  // At least one type always stays selected.
  const toggleType = (type: ExternalOperationType) => {
    setSelectedTypes((previous) => {
      if (!previous.includes(type)) {
        return [...previous, type];
      }
      return previous.length === 1 ? previous : previous.filter((item) => item !== type);
    });
    setCurrentPage(1);
  };

  return (
    <Panel title={t('investments.analysis.external.list.title')}>
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <p className={filterLabelClass}>{t('investments.analysis.external.filters.types')}</p>
          <div className="flex flex-wrap gap-2">
            {FILTER_TYPES.map((type) => (
              <TypeToggle
                key={type}
                type={type}
                active={selectedTypes.includes(type)}
                onToggle={() => toggleType(type)}
              />
            ))}
          </div>
        </div>

        <div className="sm:ml-auto">
          <label htmlFor={yearSelectId} className={filterLabelClass}>{t('investments.analysis.external.filters.year')}</label>
          <AppSelect
            id={yearSelectId}
            fullWidth={false}
            size="sm"
            className="min-w-[9.5rem]"
            value={selectedYear === null ? ALL_YEARS : String(selectedYear)}
            onChange={(value) => {
              setSelectedYear(value === ALL_YEARS ? null : Number(value));
              setCurrentPage(1);
            }}
            options={[
              { value: ALL_YEARS, label: t('investments.analysis.external.filters.allYears') },
              ...availableYears.map((year) => ({ value: String(year), label: String(year) })),
            ]}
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
        <p className="text-sm text-dark-500 dark:text-dark-400 italic">{t('investments.analysis.external.list.empty')}</p>
      ) : (
        <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">
          {operationItems.map((operation) => (
            <OperationRow key={operation.id} kind={EXTERNAL_OPERATION_KINDS[operation.type]} operation={operation} />
          ))}
        </div>
      )}

      <div className="flex items-center justify-between gap-3 pt-2">
        <p className="text-[11px] sm:text-xs font-semibold text-dark-500 dark:text-dark-400 whitespace-nowrap shrink-0">
          {t('investments.analysis.external.pagination.summary', { start: pageStart, end: pageEnd, total: totalCount })}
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
                setPageSize(Number(value));
                setCurrentPage(1);
              }}
              options={PAGE_SIZE_OPTIONS.map((size) => ({ value: String(size), label: String(size) }))}
            />
          </div>

          <Pagination currentPage={currentPage} totalPages={totalPages} onPageChange={setCurrentPage} />
        </div>
      </div>
    </Panel>
  );
}

function TypeToggle({ type, active, onToggle }: { type: ExternalOperationType; active: boolean; onToggle: () => void }) {
  const { t } = useTranslation();
  const kind = EXTERNAL_OPERATION_KINDS[type];
  const label = t(`investments.types.${kind}`);

  return (
    <button
      type="button"
      onClick={onToggle}
      aria-label={label}
      aria-pressed={active}
      title={label}
      className={[
        'px-3 py-1.5 rounded-xl text-sm font-semibold border transition-colors text-dark-600 dark:text-gray-300',
        active
          ? 'border-primary-600/50 dark:border-primary-500/50'
          : 'border-dark-300/70 dark:border-dark-700 bg-white/60 dark:bg-dark-900/40 hover:border-primary-500/40 dark:hover:border-primary-500/40',
      ].join(' ')}
    >
      <OperationKindLabel kind={kind} />
    </button>
  );
}
