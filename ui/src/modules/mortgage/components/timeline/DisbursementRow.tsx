import { useTranslation } from 'react-i18next';
import type { DisbursementTimelineEvent } from '../../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../../helpers/editorFormatters';
import { Metric } from './Metric';
import { timelineRowGridClass } from './timelineStyles';

interface Props {
  event: DisbursementTimelineEvent;
}

export function DisbursementRow({ event }: Props) {
  const { t } = useTranslation();

  return (
    <div className="px-4 md:px-5 py-2 rounded-2xl bg-sky-50/65 dark:bg-sky-900/15">
      <div className={timelineRowGridClass}>
        <div className="flex items-center h-full">
          <span className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-sky-200/70 text-sky-800 dark:bg-sky-800/60 dark:text-sky-100" title={t('mortgage.timeline.disbursement')}>
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 19V7m0 0l-4 4m4-4l4 4" />
            </svg>
          </span>
          <span className="sr-only">{t('mortgage.timeline.disbursement')}</span>
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </div>

        <div className="hidden md:block" />
        <div className="hidden md:block" />
        <div className="hidden md:block" />

        <Metric
          label={t('mortgage.schedule.principal')}
          value={`+${formatCurrency(event.amount)}`}
          valueClass="text-red-600 dark:text-red-400 text-sm md:text-base font-semibold"
        />
      </div>
    </div>
  );
}
