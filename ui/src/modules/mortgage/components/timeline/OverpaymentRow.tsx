import { useTranslation } from 'react-i18next';
import type { OverpaymentTimelineEvent } from '../../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../../helpers/editorFormatters';
import { Metric } from './Metric';
import { timelineRowGridClass } from './timelineStyles';

interface Props {
  event: OverpaymentTimelineEvent;
  isPast: boolean;
}

export function OverpaymentRow({ event, isPast }: Props) {
  const { t } = useTranslation();

  return (
    <div className={`px-4 md:px-5 py-2 rounded-2xl ${isPast ? 'bg-emerald-100/55 dark:bg-emerald-950/20' : 'bg-emerald-50/70 dark:bg-emerald-900/15'}`}>
      <div className={timelineRowGridClass}>
        <div className="flex items-center h-full">
          <span className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-emerald-200/70 text-emerald-800 dark:bg-emerald-800/60 dark:text-emerald-100" title={t('mortgage.timeline.overpayment')}>
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 5v12m0 0l-4-4m4 4l4-4" />
            </svg>
          </span>
          <span className="sr-only">{t('mortgage.timeline.overpayment')}</span>
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </div>

        <div className="hidden md:block" />

        <Metric
          label={t('mortgage.schedule.installment')}
          value={formatCurrency(event.amount)}
          valueClass="text-emerald-800 dark:text-emerald-200 text-sm md:text-base font-semibold"
        />
        <Metric
          label={t('mortgage.schedule.interest')}
          value={formatCurrency(event.accruedInterest)}
          valueClass="text-red-600 dark:text-red-400 text-sm md:text-base font-semibold"
        />
        <Metric
          label={t('mortgage.schedule.principal')}
          value={`-${formatCurrency(event.principalReduction)}`}
          valueClass="text-green-600 dark:text-green-400 text-sm md:text-base font-semibold"
        />
      </div>
    </div>
  );
}
