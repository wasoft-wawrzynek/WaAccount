import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type {
  ComparisonTimelineEvent,
  ComparisonInstallmentEvent,
  ComparisonOverpaymentEvent,
  ComparisonDisbursementEvent,
} from '../../../api/mortgage/models';
import { ComparisonInstallmentRow } from './ComparisonInstallmentRow';
import { ComparisonOverpaymentRow, ComparisonDisbursementRow } from './ComparisonEventRow';

const VISIBLE_PAST_COUNT = 4;
const VISIBLE_FUTURE_COUNT = 6;
const REVEAL_STEP = 10;

const getToday = (): Date => {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
};

const showMoreBtnClass =
  'w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80';

const showLessBtnClass =
  'w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30';

interface EventRowProps {
  event: ComparisonTimelineEvent;
  today: Date;
}

function EventRow({ event, today }: EventRowProps) {
  if (event.type === 'overpayment') {
    return <ComparisonOverpaymentRow event={event as ComparisonOverpaymentEvent} />;
  }
  if (event.type === 'disbursement') {
    return <ComparisonDisbursementRow event={event as ComparisonDisbursementEvent} />;
  }
  const e = event as ComparisonInstallmentEvent;
  const isPast = new Date(e.date) < today;
  return <ComparisonInstallmentRow event={e} isPast={isPast} />;
}

interface Props {
  events: ComparisonTimelineEvent[];
}

export function ComparisonList({ events }: Props) {
  const { t } = useTranslation();
  const today = getToday();
  const [revealedPastCount, setRevealedPastCount] = useState(0);
  const [revealedFutureCount, setRevealedFutureCount] = useState(0);

  const pastEvents = events.filter((e) => new Date(e.date) < today);
  const futureEvents = events.filter((e) => new Date(e.date) >= today);

  const pastInstallments = pastEvents.filter((e) => e.type === 'installment') as ComparisonInstallmentEvent[];
  const futureInstallments = futureEvents.filter((e) => e.type === 'installment') as ComparisonInstallmentEvent[];

  const recentPastInstallmentsCount = Math.min(VISIBLE_PAST_COUNT, pastInstallments.length);
  const olderPastInstallmentsCount = Math.max(0, pastInstallments.length - VISIBLE_PAST_COUNT);

  const upcomingFutureInstallmentsCount = Math.min(VISIBLE_FUTURE_COUNT, futureInstallments.length);
  const distantFutureInstallmentsCount = Math.max(0, futureInstallments.length - VISIBLE_FUTURE_COUNT);

  const revealedPast = Math.min(revealedPastCount, olderPastInstallmentsCount);
  const revealedFuture = Math.min(revealedFutureCount, distantFutureInstallmentsCount);

  const visiblePastInstallments = pastInstallments.slice(
    Math.max(0, pastInstallments.length - recentPastInstallmentsCount - revealedPast)
  );
  const visibleFutureInstallments = futureInstallments.slice(
    0,
    upcomingFutureInstallmentsCount + revealedFuture
  );

  const visiblePastMinDate =
    visiblePastInstallments.length > 0 ? new Date(visiblePastInstallments[0].date) : null;
  const visibleFutureMaxDate =
    visibleFutureInstallments.length > 0
      ? new Date(visibleFutureInstallments[visibleFutureInstallments.length - 1].date)
      : null;

  const isVisible = (event: ComparisonTimelineEvent): boolean => {
    const d = new Date(event.date);
    if (event.type === 'installment') {
      if (d < today) return visiblePastMinDate !== null && d >= visiblePastMinDate;
      return visibleFutureMaxDate !== null && d <= visibleFutureMaxDate;
    }
    // Non-installment events: show if in visible range
    if (d < today) return visiblePastMinDate !== null && d >= visiblePastMinDate;
    return visibleFutureMaxDate !== null && d <= visibleFutureMaxDate;
  };

  const visibleEvents = events.filter(isVisible);

  const remainingOlderPast = olderPastInstallmentsCount - revealedPast;
  const nextPastChunk = Math.min(REVEAL_STEP, remainingOlderPast);
  const remainingDistantFuture = distantFutureInstallmentsCount - revealedFuture;
  const nextFutureChunk = Math.min(REVEAL_STEP, remainingDistantFuture);

  return (
    <div className="space-y-1.5">
      {olderPastInstallmentsCount > 0 && (
        <div className="flex flex-col sm:flex-row gap-2">
          {nextPastChunk > 0 && (
            <button
              type="button"
              onClick={() => setRevealedPastCount((v) => v + REVEAL_STEP)}
              className={showMoreBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
              </svg>
              {t('mortgage.timeline.showOlderPastEvents', { count: nextPastChunk })}
            </button>
          )}
          {revealedPast > 0 && (
            <button
              type="button"
              onClick={() => setRevealedPastCount(0)}
              className={showLessBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
              </svg>
              {t('mortgage.timeline.showLess')}
            </button>
          )}
        </div>
      )}

      {visibleEvents.map((event, idx) => (
        <EventRow key={`${event.type}-${event.date}-${idx}`} event={event} today={today} />
      ))}

      {distantFutureInstallmentsCount > 0 && (
        <div className="flex flex-col sm:flex-row gap-2 mt-1.5">
          {nextFutureChunk > 0 && (
            <button
              type="button"
              onClick={() => setRevealedFutureCount((v) => v + REVEAL_STEP)}
              className={showMoreBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
              </svg>
              {t('mortgage.timeline.showMoreFutureEvents', { count: nextFutureChunk })}
            </button>
          )}
          {revealedFuture > 0 && (
            <button
              type="button"
              onClick={() => setRevealedFutureCount(0)}
              className={showLessBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
              </svg>
              {t('mortgage.timeline.showLess')}
            </button>
          )}
        </div>
      )}
    </div>
  );
}
