import { useTranslation } from 'react-i18next';
import type { ComparisonOverpaymentEvent, ComparisonDisbursementEvent } from '../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../shared/helpers';

interface OverpaymentRowProps {
  event: ComparisonOverpaymentEvent;
}

export function ComparisonOverpaymentRow({ event }: OverpaymentRowProps) {
  const { t } = useTranslation();

  return (
    <div className="px-4 md:px-5 py-1.5 rounded-xl bg-emerald-50/50 dark:bg-emerald-900/10 flex items-center gap-3">
      <span className="inline-flex h-5 w-5 items-center justify-center rounded-full bg-emerald-200/70 text-emerald-800 dark:bg-emerald-800/60 dark:text-emerald-100 flex-shrink-0">
        <svg className="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 5v12m0 0l-4-4m4 4l4-4" />
        </svg>
      </span>
      <span className="text-xs font-medium text-dark-500 dark:text-gray-400 whitespace-nowrap">
        {formatDate(event.date)}
      </span>
      <span className="text-xs font-semibold text-emerald-700 dark:text-emerald-300">
        {formatCurrency(event.amount)}
      </span>
      <span className="text-[10px] text-dark-400 dark:text-gray-500">
        {event.isInScenario
          ? t('mortgage.comparison.inBoth')
          : t('mortgage.comparison.mainOnly')}
      </span>
    </div>
  );
}

interface DisbursementRowProps {
  event: ComparisonDisbursementEvent;
}

export function ComparisonDisbursementRow({ event }: DisbursementRowProps) {
  const { t } = useTranslation();

  return (
    <div className="px-4 md:px-5 py-1.5 rounded-xl bg-sky-50/50 dark:bg-sky-900/10 flex items-center gap-3">
      <span className="inline-flex h-5 w-5 items-center justify-center rounded-full bg-sky-200/70 text-sky-800 dark:bg-sky-800/60 dark:text-sky-100 flex-shrink-0">
        <svg className="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
        </svg>
      </span>
      <span className="text-xs font-medium text-dark-500 dark:text-gray-400 whitespace-nowrap">
        {formatDate(event.date)}
      </span>
      <span className="text-xs font-semibold text-sky-700 dark:text-sky-300">
        {formatCurrency(event.amount)}
      </span>
      <span className="text-[10px] text-dark-400 dark:text-gray-500">
        {event.isInScenario
          ? t('mortgage.comparison.inBoth')
          : t('mortgage.comparison.mainOnly')}
      </span>
    </div>
  );
}
