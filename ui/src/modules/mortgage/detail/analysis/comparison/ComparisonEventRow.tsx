import { useTranslation } from 'react-i18next';
import type { ComparisonEvent } from '../../../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../../../shared/helpers';

interface Props {
  event: ComparisonEvent;
}

export function ComparisonEventRow({ event }: Props) {
  const { t } = useTranslation();

  if (event.type === 'disbursement') {
    return (
      <div className="px-3 md:px-4 py-1 flex items-center gap-3 rounded-lg bg-sky-50/50 dark:bg-sky-900/10 border-l-2 border-sky-300 dark:border-sky-700">
        <span className="inline-flex h-5 w-5 items-center justify-center rounded-full bg-sky-200/70 text-sky-800 dark:bg-sky-800/60 dark:text-sky-100 flex-shrink-0">
          <svg className="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 19V7m0 0l-4 4m4-4l4 4" />
          </svg>
        </span>
        <span className="text-xs text-sky-700 dark:text-sky-300 font-medium">
          {formatDate(event.date)} — {t('mortgage.comparison.events.disbursement')} +{formatCurrency(event.amount)}
          {event.scope === 'mainOnly' && (
            <span className="ml-1 text-[10px] opacity-60">({t('mortgage.comparison.events.mainOnly')})</span>
          )}
        </span>
      </div>
    );
  }

  const scopeClass = event.scope === 'mainOnly'
    ? 'bg-emerald-50/50 dark:bg-emerald-900/10 border-emerald-300 dark:border-emerald-700 text-emerald-700 dark:text-emerald-300'
    : event.scope === 'altOnly'
    ? 'bg-violet-50/50 dark:bg-violet-900/10 border-violet-300 dark:border-violet-700 text-violet-700 dark:text-violet-300'
    : 'bg-teal-50/50 dark:bg-teal-900/10 border-teal-300 dark:border-teal-700 text-teal-700 dark:text-teal-300';

  return (
    <div className={`px-3 md:px-4 py-1 flex items-center gap-3 rounded-lg border-l-2 ${scopeClass}`}>
      <span className="inline-flex h-5 w-5 items-center justify-center rounded-full bg-current/10 flex-shrink-0">
        <svg className="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 5v12m0 0l-4-4m4 4l4-4" />
        </svg>
      </span>
      <span className="text-xs font-medium">
        {formatDate(event.date)} — {t('mortgage.comparison.events.overpayment')} {formatCurrency(event.amount)}
        {event.scope === 'mainOnly' && (
          <span className="ml-1 opacity-60 text-[10px]">({t('mortgage.comparison.events.mainOnly')})</span>
        )}
        {event.scope === 'altOnly' && (
          <span className="ml-1 opacity-60 text-[10px]">({t('mortgage.comparison.events.altOnly')})</span>
        )}
      </span>
    </div>
  );
}
