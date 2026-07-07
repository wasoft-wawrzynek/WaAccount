import { useTranslation } from 'react-i18next';
import type { InstallmentTimelineEvent } from '../../../../../api/mortgage/models';
import { formatCurrency, formatDate } from '../../../shared/helpers';
import { Metric } from './Metric';
import { timelineRowGridClass } from './timelineStyles';

interface Props {
  event: InstallmentTimelineEvent;
  isPast: boolean;
  isNext: boolean;
}

export function InstallmentRow({ event, isPast, isNext }: Props) {
  const { t } = useTranslation();

  const containerClass = [
    'px-4 md:px-5 py-3 rounded-2xl transition-all',
    isNext
      ? 'bg-white/80 dark:bg-dark-800/65 ring-2 ring-primary-500/60 dark:ring-primary-400/60 shadow-[0_0_0_6px_rgba(255,255,255,0.35)] dark:shadow-[0_0_0_6px_rgba(15,23,42,0.28)]'
      : isPast
      ? 'bg-slate-100/60 dark:bg-slate-900/35'
      : event.isGracePeriod
      ? 'bg-amber-50/35 dark:bg-amber-900/10'
      : 'bg-white/35 dark:bg-dark-900/15',
  ].join(' ');

  const valueClass = isNext ? 'text-base md:text-lg font-bold' : 'text-sm md:text-base font-semibold';

  return (
    <div className={containerClass}>
      <div className={timelineRowGridClass}>
        <div className="flex items-center gap-3 md:block col-span-2 md:col-span-1">
          {event.isGracePeriod ? (
            <span
              className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-amber-300 text-amber-900 text-[11px] font-black uppercase tracking-[0.04em]"
              title={t('mortgage.timeline.gracePeriod')}
            >
              #{event.installmentNumber}
            </span>
          ) : (
            <div className="text-xs font-black uppercase tracking-[0.18em] text-dark-400 dark:text-gray-500">
              #{event.installmentNumber}
            </div>
          )}
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap col-span-2 md:col-span-1">
          {isNext && (
            <span className="hidden md:inline-flex mb-1 px-2 py-0.5 rounded-full bg-primary-500 text-dark-900 text-[10px] font-bold uppercase tracking-wide">
              {t('mortgage.timeline.current')}
            </span>
          )}
          <div>{formatDate(event.date)}</div>
        </div>

        <Metric
          label={t('mortgage.timeline.balanceBefore')}
          value={formatCurrency(event.balanceBefore)}
          valueClass={`text-dark-800 dark:text-gray-100 ${valueClass}`}
        />
        <Metric
          label={t('mortgage.timeline.installment')}
          value={formatCurrency(event.installmentAmount)}
          valueClass={`text-dark-900 dark:text-white ${valueClass}`}
        />
        <Metric
          label={t('mortgage.timeline.interest')}
          value={formatCurrency(event.interestAmount)}
          valueClass={`text-red-600 dark:text-red-400 ${valueClass}`}
        />
        <Metric
          label={t('mortgage.timeline.principal')}
          value={`-${formatCurrency(event.principalAmount)}`}
          valueClass={`text-green-600 dark:text-green-400 ${valueClass}`}
        />
      </div>
    </div>
  );
}
