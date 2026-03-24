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

  const installmentEvents = events.filter((e) => e.type === 'installment');
  const pastInstallments = installmentEvents.filter((e) => new Date(e.date) < today);
  const futureInstallments = installmentEvents.filter((e) => new Date(e.date) >= today);

  const firstFutureInstallmentDate =
    futureInstallments.length > 0 ? new Date(futureInstallments[0].date) : null;
  const lastPastInstallmentDate =
    pastInstallments.length > 0 ? new Date(pastInstallments[pastInstallments.length - 1].date) : null;

  const pastCutoffDate =
    pastInstallments.length > VISIBLE_PAST_COUNT
      ? new Date(pastInstallments[pastInstallments.length - VISIBLE_PAST_COUNT].date)
      : null;

  const futureCutoffDate =
    futureInstallments.length > VISIBLE_FUTURE_COUNT
      ? new Date(futureInstallments[VISIBLE_FUTURE_COUNT - 1].date)
      : null;

  const olderPastInstallmentsCount = pastInstallments.length - VISIBLE_PAST_COUNT;
  const olderPastInstallmentsShown = Math.min(revealedPastCount, Math.max(0, olderPastInstallmentsCount));
  const olderPastCutoffDate =
    olderPastInstallmentsCount > 0 && olderPastInstallmentsShown < olderPastInstallmentsCount
      ? new Date(pastInstallments[olderPastInstallmentsCount - olderPastInstallmentsShown - 1].date)
      : null;

  const distantFutureInstallmentsCount = futureInstallments.length - VISIBLE_FUTURE_COUNT;
  const distantFutureInstallmentsShown = Math.min(revealedFutureCount, Math.max(0, distantFutureInstallmentsCount));

  const shouldShowEvent = (event: ComparisonTimelineEvent): boolean => {
    const eventDate = new Date(event.date);

    if (event.type !== 'installment') {
      if (eventDate < today) {
        if (pastCutoffDate && eventDate < pastCutoffDate) {
          if (!olderPastCutoffDate || eventDate >= olderPastCutoffDate) {
            return true;
          }
          return olderPastCutoffDate ? eventDate >= olderPastCutoffDate : false;
        }
        return !pastCutoffDate || eventDate >= pastCutoffDate;
      } else {
        if (futureCutoffDate && eventDate > futureCutoffDate) {
          const futureIdx = futureInstallments.findIndex((e) => new Date(e.date) >= eventDate);
          if (futureIdx >= VISIBLE_FUTURE_COUNT) {
            return futureIdx < VISIBLE_FUTURE_COUNT + distantFutureInstallmentsShown;
          }
        }
        return true;
      }
    }

    if (eventDate < today) {
      if (!lastPastInstallmentDate) return false;
      if (!pastCutoffDate) return true;
      if (eventDate >= pastCutoffDate) return true;
      if (olderPastCutoffDate && eventDate >= olderPastCutoffDate) return true;
      return false;
    } else {
      if (firstFutureInstallmentDate && eventDate <= (futureCutoffDate ?? new Date(8640000000000000))) return true;
      if (!futureCutoffDate) return true;
      const futureIdx = futureInstallments.findIndex((e) => new Date(e.date).getTime() === eventDate.getTime());
      return futureIdx < VISIBLE_FUTURE_COUNT + distantFutureInstallmentsShown;
    }
  };

  const visibleEvents = events.filter(shouldShowEvent);
  const remainingOlderPast = Math.max(0, olderPastInstallmentsCount - revealedPastCount);
  const nextPastChunk = Math.min(REVEAL_STEP, remainingOlderPast);
  const remainingDistantFuture = Math.max(0, distantFutureInstallmentsCount - revealedFutureCount);
  const nextFutureChunk = Math.min(REVEAL_STEP, remainingDistantFuture);

  return (
    <div className="space-y-1.5">
      {olderPastInstallmentsCount > 0 && (
        <div className="flex flex-col sm:flex-row gap-2">
          {nextPastChunk > 0 && (
            <button
              type="button"
              onClick={() => setRevealedPastCount((v) => Math.min(v + REVEAL_STEP, olderPastInstallmentsCount))}
              className={showMoreBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
              </svg>
              {t('mortgage.timeline.showOlderPastEvents', { count: nextPastChunk })}
            </button>
          )}
          {revealedPastCount > 0 && (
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
              onClick={() => setRevealedFutureCount((v) => Math.min(v + REVEAL_STEP, distantFutureInstallmentsCount))}
              className={showMoreBtnClass}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
              </svg>
              {t('mortgage.timeline.showMoreFutureEvents', { count: nextFutureChunk })}
            </button>
          )}
          {revealedFutureCount > 0 && (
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
